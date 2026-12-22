using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static FlappyTemplate.SlotClassic;
using static FlappyTemplate.UiSlotParts;

namespace FlappyTemplate
{
    // One menu per layout. Keep the navbar's game callbacks, but use the same seven rows,
    // artwork and measurements as the Classic web preview.
    internal sealed class SlotClassicMenu
    {
        private const string Pref = "FlappyTemplate.Classic.";
        private static readonly string[] Names = { "Mint","Aqua","Sky","Lavender","Orchid","Pink","Lime","Lemon","Gold","Apricot","Coral","Silver" };
        private static readonly string[] Colors = { "62e8bc","55dcef","78b6ff","ba9bff","e695fc","ff91be","b0ee67","f5ef76","ffd060","ffad70","ff8285","e1e4eb" };
        private readonly UiSlotLayout owner;
        private readonly List<(string time, decimal bet, decimal win)> recent = new();
        private int games, wins, accent;
        private decimal spent, paid, best;
        private bool winsOnly;
        private RoundedBox panel;
        private UiWindow modal;
        private SlotHowToPlayContext guide;
        private RectTransform body;
        private GameObject palette;
        private float width, unit, screenHeight, screenWidth;
        private int page;
        private bool wide;
        private string menuDestination;
        private bool soundDirty, musicDirty;
        private static Color Ink => UiSlotSkin.Accent;
        private static Color Dark => new Color32(22,23,27,255);
        private static Color Tint => Color.Lerp(Surface, Ink, .14f);
        private string Money(decimal n) => SlotClassic.Figure(owner.Bet.Format(n));
        public int SpinSpeed { get; private set; }
        public bool ShowMarkers { get; set; }
        public bool Hints { get; private set; }
        public bool BalanceVisible { get; private set; }
        public bool IsOpen => modal != null && modal.IsOpen;

        public SlotClassicMenu(UiSlotLayout layout)
        {
            owner = layout;
            ShowMarkers = PlayerPrefs.GetInt(Pref + "HotkeyMarkers", 0) != 0;
            SpinSpeed = Mathf.Clamp(PlayerPrefs.GetInt(Pref + "SpinSpeed", 0), 0, 2);
            Hints = PlayerPrefs.GetInt(Pref + "Hints", 1) != 0;
            BalanceVisible = PlayerPrefs.GetInt(Pref + "Balance", 1) != 0;
            accent = Mathf.Clamp(PlayerPrefs.GetInt(Pref + "Color", 11), 0, Colors.Length - 1);
            if (Ink != Swatch(accent)) UiSlotSkin.SetAccent(Swatch(accent));
        }

        private static Color Swatch(int i)
        {
            ColorUtility.TryParseHtmlString("#" + Colors[i], out var color);
            return color;
        }

        public void Record(decimal bet, decimal win)
        {
            if (bet <= 0m) return;
            games++;
            if (win >= bet) wins++;
            spent += bet;
            paid += win;
            best = Math.Max(best, win);
            recent.Insert(0, (DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture), bet, win));
            if (recent.Count > 50) recent.RemoveAt(recent.Count - 1);
            if (IsOpen && (page == 2 || page == 3)) Render();
        }

        private static RoundedBox Box(Transform host, string name, Color fill, float x, float y, float w, float h, float radius = 12f)
        {
            var box = UiWindowParts.Box(host, name);
            box.raycastTarget = false;
            Pill(box, fill, radius);
            UiSlotParts.Place(box, x, y, w, h);
            return box;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, float x, float y,
            float w, float h, float size, Color ink, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
        {
            var label = Label(parent, name, size, align, bold);
            label.font = Body;
            label.color = ink;
            label.text = Translator.Label(text);
            UiSlotParts.Place(label, x, y, w, h);
            return label;
        }

        private static Button Key(Transform host, string name, float x, float y, float w, float h,
            Color fill, Action action, bool menu = false)
        {
            var key = Button(host, name);
            UiSlotParts.Place(key, x, y, w, h);
            Pill(key.GetComponent<RoundedBox>(), fill, 12f);
            On(key, () => action());
            SlotClassicButton.Set(key, true, menu);
            return key;
        }

        public void Place(RectTransform zone, float center, Vector2 size, float top, float scale)
        {
            unit = scale;
            screenWidth = size.x / unit;
            screenHeight = size.y / unit;
            wide = screenHeight <= 430f && screenWidth > screenHeight;
            float w = Mathf.Min(wide ? 440f : 242f, screenWidth - 20f);
            float left = Mathf.Clamp(center - w * unit / 2f, 10f * unit, size.x - (w + 10f) * unit);
            UiSlotParts.Place(zone, left, 0f, w * unit, top);
            SlotClassic.Pointer(zone, center - left - w * unit / 2f, unit);
            if (guide != null && guide.IsOpen)
                guide.Resize(unit);
            else if (IsOpen && !Mathf.Approximately(modal.Rect.rect.width, Mathf.Min(408f,screenWidth - 24f)))
                Render();
            else if (IsOpen)
            {
                modal.SetScale(unit);
                modal.MaxHeight = screenHeight - 26f;
            }
        }

        public void Show(bool open, bool classic)
        {
            var nav = owner.Navbar;
            if (nav.gameObject.activeSelf == classic)
                nav.gameObject.SetActive(!classic);
            if (panel != null) panel.gameObject.SetActive(classic && open);
            if (!classic)
            {
                if (IsOpen) modal.Close();
                return;
            }
            if (!open || unit <= 0f) return;
            var zone = (RectTransform)nav.transform.parent;
            panel = UiWindowParts.Box(zone, "Classic Menu");
            Pill(panel, UiSlotSkin.Popover, 18f);
            panel.raycastTarget = true;
            SlotClassicShadow.Set(panel, true);
            int i = 0;
            float row = wide ? 41.55f : 44.9f;
            float w = zone.rect.width / unit;
            float cell = (w - 16f) / (wide ? 2 : 1);
            void Add(int icon, string label, NavbarButton source = null)
            {
                if (source != null && !source.Enabled) return;
                int index = i++;
                var key = Key(panel.transform, "Item " + index, 8f + (wide ? index % 2 * cell : 0f),
                    8f + row * (wide ? index / 2 : index), cell, row, Color.clear, () =>
                    {
                        source?.OnPressed?.Invoke();
                        owner.MenuOpen = false;
                        if (source != null) nav.OnPressed.Invoke(source.Kind);
                        if (icon == 12) nav.GoHome();
                        else if (icon > 0) Open(icon);
                    }, true);
                key.gameObject.SetActive(true);
                var host = key.transform;
                var symbol = Symbol(host, "Icon", Mathf.Max(0, icon), Ink, 9f, row / 2f - 10f, 20f);
                symbol.enabled = icon > 0;
                var custom = UiWindowParts.Picture(host, "Custom");
                custom.sprite = source?.Icon;
                custom.enabled = icon == 0 && custom.sprite != null;
                custom.raycastTarget = false;
                UiSlotParts.Place(custom, 9f, row / 2f - 10f, 20f, 20f);
                Text(host, "Name", label, 40f, 0f, cell - 65f, row, wide ? 13f : 14f, Paper);
                Symbol(host, "Chevron", 8, Muted, cell - 23f, row / 2f - 8f, 16f);
            }
            NavbarButton Find(ENavbarButton kind) => nav.Buttons.Find(b => b != null && b.Kind == kind);
            Add(1, "Settings");
            Add(2, "statistics.title", Find(ENavbarButton.Statistics));
            Add(3, "game_history.title");
            Add(4, "fairness.title", Find(ENavbarButton.Fairness));
            Add(5, "hotkeys.title", Find(ENavbarButton.Hotkeys));
            Add(6, "sound.title", Find(ENavbarButton.Sound));
            Add(7, "how_to_play.title", Find(ENavbarButton.HowToPlay));
            foreach (var b in nav.Buttons)
                if (b != null && b.Kind == ENavbarButton.Custom) Add(0, b.Label, b);
            menuDestination = nav.Destination;
            if (nav.CanReturn) Add(12, "navbar.home", Find(ENavbarButton.Home));
            for (int j = i; j < panel.transform.childCount; j++) panel.transform.GetChild(j).gameObject.SetActive(false);
            float height = 16f + row * (wide ? (i + 1) / 2 : i);
            float fit = Mathf.Min(unit, (zone.rect.height - 10f * unit) / height);
            UiWindowParts.Pin(panel.rectTransform, new Vector2(.5f, 0f), new Vector2(w, height), Vector2.zero);
            panel.rectTransform.localScale = Vector3.one * fit;
        }

        public void Update()
        {
            // The host can send or withdraw the return address while the menu is open.
            if (owner.MenuOpen && owner.Skin.Classic && menuDestination != owner.Navbar.Destination)
                Show(true, true);
            if (!IsOpen) return;
            if (guide != null && guide.IsOpen)
            {
                guide.Update(unit);
                if (!modal.IsFront) return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (palette != null && palette.activeSelf) palette.SetActive(false);
                else modal.Close();
            }
        }

        public void Close()
        {
            if (IsOpen) modal.CloseInstant();
            ReleaseGuide();
            Flush();
        }

        internal void OpenGuide()
        {
            if (!owner.isActiveAndEnabled || owner.Asking || unit <= 0f) return;
            owner.MenuOpen = false;
            owner.StopAuto();
            Open(7);
        }

        internal void RefreshGuide() => guide?.Resize(unit, refresh: true);

        private void HideGuide()
        {
            if (guide == null || !guide.IsOpen) return;
            try
            {
                var events = EventSystem.current;
                if (events != null && events.currentSelectedGameObject != null &&
                    events.currentSelectedGameObject.transform.IsChildOf(modal.transform))
                    events.SetSelectedGameObject(null);
                guide.Hide();
            }
            finally { owner.ReadGuide(false); }
        }

        internal void ReleaseGuide()
        {
            var old = guide;
            if (old == null) return;
            try
            {
                if (old.IsOpen && modal != null) modal.CloseInstant();
                HideGuide();
            }
            finally
            {
                guide = null;
                old.Release();
            }
        }

        private void Open(int view)
        {
            if (guide != null && guide.IsOpen) return;
            bool native = view == 7 && owner.HowToPlayContent != null;
            if (native && (owner.Asking || !owner.isActiveAndEnabled)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!native && view == 7 && !HowToPlay.IsKnownEmpty && (string.IsNullOrEmpty(owner.GameInstructions) || StateManager.Inst?.MainState?.SystemState?.GameId != null))
            {
                HowToPlay.ShowClassic(Ink);
                return;
            }
#endif
            if (modal == null)
            {
                modal = UiWindowBuilder.Create(owner.transform, "Classic Dialog").Size(408f, 300f)
                    .Backdrop(new Color32(8,9,15,145)).Done();
                modal.OnClosed.AddListener(Flush);
                modal.OnClosed.AddListener(HideGuide);
            }
            page = view;
            winsOnly = false;
            Render();
            if (native)
            {
                guide ??= new SlotHowToPlayContext(owner, modal);
                owner.ReadGuide(true);
                try
                {
                    guide.Show(unit);
                }
                catch (Exception error)
                {
                    Debug.LogException(error, owner);
                    ReleaseGuide();
                }
                return;
            }
            modal.ScrollToTop();
            modal.Open();
        }

        private void Render()
        {
            Flush();
            if (body != null)
            {
                body.gameObject.SetActive(false);
                body.SetParent(null, false);
                UnityEngine.Object.Destroy(body.gameObject);
            }
            float w = Mathf.Min(408f, screenWidth - 24f);
            modal.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
            SlotClassic.Center(modal);
            modal.SetScale(unit);
            modal.MaxHeight = screenHeight - 26f;
            Pill(modal.Panel, Surface, 24f);
            Header(modal, false);
            float pad = screenWidth <= 420f ? 16f : 24f;
            modal.SetContentPadding(pad, 0f, pad, pad);
            UiWindowParts.Stretch(modal.TitleText.rectTransform, pad, 0f, pad + 42f, 0f);
            modal.CloseBox.rectTransform.anchoredPosition = new Vector2(-pad, -21f);
            width = w - pad * 2f;
            palette = null;
            body = null;
            string[] titles = { "", "Settings", "statistics.title", "game_history.title", "fairness.title",
                "hotkeys.title", "sound.title", "how_to_play.title" };
            modal.Title = Translator.Label(titles[page]);
            if (page == 7 && owner.HowToPlayContent != null) return;
            body = UiWindowParts.Rect(modal.Content, "Page");
            float h = page switch
            {
                1 => Settings(), 2 => Statistics(), 3 => History(), 4 => Fairness(),
                5 => Keys(), 6 => Audio(), _ => Rules()
            };
            UiSlotParts.Place(body, 0f, 0f, width, h);
            SlotWindowLook.Fit(modal, h);
            SlotClassic.WindowType(modal, true, true);
        }

        private void Toggle(string name, string text, float y, bool on, Action<bool> set)
        {
            var control = new SlotWindowLook.Toggle();
            control.Build(body, name, 15f, Paper, TextAlignmentOptions.Left, () => { on = !on; set(on); control.Show(on, true); });
            control.Text.text = Translator.Label(text);
            control.Place(0f, y, width, 50f, true);
            control.Show(on, true);
        }

        private float Settings()
        {
            Text(body, "Speed Title", "slot.spin_speed", 0, 4, width, 20, 15, Paper);
            var speeds = Box(body, "Spin Speed", Dark, 0, 36, width, 46);
            string[] labels = { "slot.normal", "slot.turbo", "slot.super_turbo" };
            float segment = (width - 8f) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                int level = i;
                bool selected = SpinSpeed == level;
                var button = Key(speeds.transform, "Speed " + level, 4 + segment * level, 4, segment, 38,
                    selected ? Tile : Color.clear, () =>
                    {
                        if (SpinSpeed == level) return;
                        SpinSpeed = level;
                        PlayerPrefs.SetInt(Pref + "SpinSpeed", level);
                        owner.ApplySpinSpeed();
                        Render();
                    });
                if (selected)
                {
                    var border = button.GetComponent<RoundedBox>();
                    border.SetBorderColor(Ink);
                    border.SetBorderSize(1.5f);
                }
                Text(button.transform, "Label", labels[level], 4, 0, segment - 8, 38, 14,
                    selected ? Ink : Muted, TextAlignmentOptions.Center, selected);
            }
            Toggle("Balance", "Show balance", 94, BalanceVisible, value =>
            {
                BalanceVisible = value;
                PlayerPrefs.SetInt(Pref + "Balance", value ? 1 : 0);
                owner.ShowBalance();
            });
            Toggle("Hints", "Show game hints", 144, Hints, value =>
            {
                Hints = value;
                PlayerPrefs.SetInt(Pref + "Hints", value ? 1 : 0);
                owner.RefreshHints();
            });
            Toggle("Keys", "Enable hotkeys", 194, Hotkeys.Enabled, value => Hotkeys.Enabled = value);
            Text(body, "Accent", "slot.accent", 0, 244, width - 48, 50, 15, Paper);
            var color = Key(body, "Accent Color", width - 44, 247, 44, 44, Color.clear, ShowPalette);
            Box(color.transform, "Dot", Ink, 7, 7, 30, 30, 15);
            return 294;
        }

        private void ShowPalette()
        {
            if (modal.IsScrolling)
            {
                modal.Scroller.StopMovement();
                modal.Scroller.verticalNormalizedPosition = 0f;
            }
            if (palette != null)
            {
                palette.SetActive(true);
                return;
            }

            // Keep the palette above its swatch without resizing or scrolling the dialog.
            var layer = UiWindowParts.Rect(body, "Color Picker");
            UiWindowParts.Stretch(layer, 0, 0, 0, 0);
            palette = layer.gameObject;
            var dismiss = Button(layer, "Dismiss");
            UiWindowParts.Stretch((RectTransform)dismiss.transform, 0, 0, 0, 0);
            Pill(dismiss.GetComponent<RoundedBox>(), new Color(0, 0, 0, .12f), 12);
            On(dismiss, () => layer.gameObject.SetActive(false));

            var tray = Box(layer, "Palette", Dark, 0, 92, width, 146);
            tray.raycastTarget = true;
            SlotClassicShadow.Set(tray, true);
            float dx = (width - 8) / 6f;
            for (int i = 0; i < Colors.Length; i++)
            {
                int index = i;
                var key = Key(tray.transform, Names[i], 4 + dx * (i % 6), 21 + 60 * (i / 6), dx, 44, Color.clear, () =>
                {
                    accent = index;
                    PlayerPrefs.SetInt(Pref + "Color", index);
                    UiSlotSkin.SetAccent(Swatch(index));
                    Render();
                });
                Box(key.transform, "Dot", Swatch(i), dx / 2 - 15, 7, 30, 30, 15);
                if (i != accent) continue;
                var rim = Box(key.transform, "Rim", Color.clear, dx / 2 - 20, 2, 40, 40, 20);
                rim.SetBorderColor(Ink);
                rim.SetBorderSize(2f);
                Symbol(key.transform, "Check", 9, Dark, dx / 2 - 11, 11, 22);
            }
        }

        private void Fact(int i, string label, string value, float y)
        {
            Text(body, "Label " + i, label, 0, y, width * .54f, 40, 14, Muted);
            Text(body, "Value " + i, value, width * .54f, y, width * .46f, 40, 14, Paper, TextAlignmentOptions.Right, true);
        }

        private float Paragraph(string text, float y)
        {
            var label = Text(body, "Note", text, 0, y, width, 40, 13, Muted);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = false;
            label.fontSize = 13f;
            label.lineSpacing = 8;
            float h = Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y) + 4f;
            UiSlotParts.Place(label, 0, y, width, h);
            return y + h;
        }

        private float Statistics()
        {
            Box(body, "Summary", Tint, 0, 0, width, 113);
            Text(body, "Net", "Net result", 0, 14, width, 20, 14, Paper, TextAlignmentOptions.Center);
            Text(body, "Result", (paid > spent ? "+" : "") + Money(paid - spent), 8, 36, width - 16, 42, 30, Ink, TextAlignmentOptions.Center, true);
            Text(body, "Session", Translator.Label("Current session") + (string.IsNullOrEmpty(owner.CoinCode) ? "" : " · " + owner.CoinCode), 0, 82, width, 18, 12, Muted, TextAlignmentOptions.Center);
            Fact(0, "Rounds played", games.ToString(), 121);
            Fact(1, "Winning rounds", wins.ToString(), 161);
            Fact(2, "Total bet", Money(spent), 201);
            Fact(3, "Total won", Money(paid), 241);
            Fact(4, "Biggest win", Money(best), 281);
            return Paragraph("Only completed paid rounds from this session are included.", 333);
        }

        private float History()
        {
            Box(body, "Modes", new Color32(21,22,26,255), 0, 0, width, 46);
            for (int i = 0; i < 2; i++)
            {
                bool active = winsOnly == (i == 1);
                var key = Key(body, "Filter " + i, 4 + i * (width - 8) / 2, 4, (width - 8) / 2, 38,
                    active ? Tile : Color.clear, () => { if (!active) { winsOnly = !winsOnly; Render(); modal.ScrollToTop(); } });
                Text(key.transform, "Label", i == 0 ? "All spins" : "Wins", 0, 0, (width - 8) / 2, 38, 14, active ? Ink : Muted, TextAlignmentOptions.Center);
            }
            float y = 56f;
            void Row(string time, string cost, string result, string win, bool good, bool head = false)
            {
                float cell = width / 4.25f;
                float size = head || width < 350 ? 12 : 14;
                string[] cells = {time, cost, result, win};
                for (int i = 0; i < 4; i++)
                {
                    float x = i == 0 ? 0 : (i + .25f) * cell;
                    float span = i == 0 ? cell * 1.25f : cell;
                    if (i == 2 && !head) Box(body, "Badge "+y, good ? Tint : Tile, x + 4, y + 9, span - 4, 24, 7);
                    Text(body, "Cell "+y+" "+i, cells[i], x + 2, y, span - 4, 42, size, head ? Muted : good && i >= 2 ? Ink : Paper,
                        i == 0 ? TextAlignmentOptions.Left : i == 2 && !head ? TextAlignmentOptions.Center : TextAlignmentOptions.Right, i >= 2 && !head);
                }
                y += 42;
            }
            Row("Round","Bet","Result","Win",false,true);
            foreach (var entry in recent)
            {
                bool good = entry.win >= entry.bet;
                if (winsOnly && !good) continue;
                Row(entry.time, Money(entry.bet), (entry.win / entry.bet).ToString("0.##", CultureInfo.InvariantCulture) + "×", Money(entry.win), good);
            }
            if (y == 98f) return Paragraph("game_history.no_bets", y + 12);
            return y;
        }

        private float Fairness()
        {
            var seeds = StateManager.Inst?.MainState?.Seeds;
            bool hosted = StateManager.Inst?.MainState?.SystemState?.GameId != null;
            Box(body, "Information", Tint, 0, 0, width, 106);
            Text(body, "Mode", hosted ? "fairness.current_pair" : "Local demo", 16, 12, width - 32, 24, 16, Ink, TextAlignmentOptions.Left, true);
            var info = Text(body, "Info", hosted ? "fairness.server_sha512" : "This practice session has no server seed or signed round record to verify.", 16, 40, width - 32, 52, 13, Paper);
            info.textWrappingMode = TextWrappingModes.Normal;
            Fact(0, hosted ? "common.client_seed" : "Random source", hosted ? seeds?.ClientSalt ?? "—" : "Unity", 114);
            Fact(1, hosted ? "common.nonce" : "Preview seed", hosted ? seeds?.Nonce.ToString() ?? "—" : "None", 154);
            Fact(2, hosted ? "fairness.bets_made" : "Spin scenario", hosted ? seeds?.TotalBetsMade.ToString() ?? "—" : "Practice", 194);
            float y = Paragraph(hosted ? seeds?.ServerSeedSha512 ?? "common.na" : "Practice rounds are generated locally.", 246) + 20;
            if (hosted)
            {
                ActionButton("Seeds","fairness.title",y,()=>{modal.Close();owner.Navbar.ShowFairness();});
                y += 58;
            }
            ActionButton("History","View game history",y,()=>Open(3));
            return y + 50;
        }

        private void ActionButton(string name, string text, float y, Action click)
        {
            var key = Key(body, name, 0, y, width, 50, Ink, click);
            Text(key.transform, "Text", text, 8, 0, width - 16, 50, 16, Dark, TextAlignmentOptions.Center, true);
        }

        private float Keys()
        {
            Toggle("Keys", "Enable hotkeys", 0, Hotkeys.Enabled, value => { Hotkeys.Enabled = value; Render(); });
            Toggle("Markers", "slot.show_hotkey_markers", 50, ShowMarkers, value =>
            {
                owner.ShowHotkeyMarks = value;
                PlayerPrefs.SetInt(Pref + "HotkeyMarkers", value ? 1 : 0);
            });
            float y = 108;
            foreach (var key in Hotkeys.Bindings)
            {
                if (key.Label == "slot.free_spins" && !owner.FreeSpins.Any) continue;
                var cap = HotkeyCaps.Name(key.Key);
                bool arrow = key.Key == KeyCode.UpArrow || key.Key == KeyCode.DownArrow;
                float span = !arrow && cap.Length > 2 ? 62 : 32;
                string label = key.Label;
                if (Translator.Locale == ELocale.en_US)
                    label = key.Label switch
                    {
                        "slot.play" => "Spin / stop autoplay", "slot.key_level_up" => "Raise bet",
                        "slot.key_level_down" => "Lower bet", "slot.bet_amount" => "Bet levels",
                        "slot.auto" => "Autoplay", _ => label
                    };
                Text(body,"Name "+y,label,0,y,width - span - 8,40,14,Muted);
                Box(body,"Key "+y,Tile,width-span,y+4,span,32,7);
                if (arrow)
                    Symbol(body,"Arrow "+y,key.Key == KeyCode.UpArrow ? 10 : 11,Paper,width-span/2-12,y+8,24);
                else Text(body,"Code "+y,cap,width-span,y+4,span,32,14,Hotkeys.Enabled ? Ink : Paper,TextAlignmentOptions.Center,true);
                y += 40;
            }
            return Paragraph("Shortcuts work while the game has focus and no window is open.", y + 12);
        }

        private void Flush()
        {
            if (soundDirty) Sounds.Commit(ESoundChannel.Sound);
            if (musicDirty) Sounds.Commit(ESoundChannel.Music);
            soundDirty = musicDirty = false;
        }

        private float Audio()
        {
            bool enabled = Sounds.SoundOn || Sounds.MusicOn;
            Toggle("Master", "Sound enabled", -3, enabled, value => { Sounds.SoundOn = Sounds.MusicOn = value; Render(); });
            for (int i = 0; i < 2; i++)
            {
                var channel = i == 0 ? ESoundChannel.Sound : ESoundChannel.Music;
                float y = 46 + 64 * i;
                Text(body,"Channel "+i,i==0 ? (Translator.Locale == ELocale.en_US ? "Effects" : "sound.effects") : "sound.music",0,y,width-64,28,14,Muted);
                var reading = Text(body,"Volume "+i,"",width-64,y,64,28,16,Ink,TextAlignmentOptions.Right,true);
                var rail = Box(body,"Slider "+i,Color.clear,0,y+23,width,28);
                rail.raycastTarget = true;
                var line = Box(rail.transform,"Rail",new Color32(78,79,85,255),0,11,width,6,3);
                var fill = Box(line.transform,"Fill",Ink,0,0,width,6,3);
                var holder = UiWindowParts.Rect(rail.transform,"Handle area");
                UiWindowParts.Stretch(holder,7,0,7,0);
                var knob = Box(holder,"Thumb",Ink,0,0,14,14,7);
                knob.rectTransform.pivot = Vector2.one * .5f;
                knob.rectTransform.anchoredPosition = Vector2.zero;
                var slider = rail.gameObject.AddComponent<Slider>();
                slider.transition = Selectable.Transition.None;
                slider.navigation = new Navigation {mode=Navigation.Mode.None};
                slider.handleRect = knob.rectTransform;
                slider.fillRect = fill.rectTransform;
                knob.rectTransform.sizeDelta = new Vector2(14,-14);
                fill.rectTransform.sizeDelta = Vector2.zero;
                slider.interactable = enabled;
                float volume = Sounds.Volume(channel);
                slider.SetValueWithoutNotify(volume);
                reading.text = Mathf.RoundToInt(volume * 100) + "%";
                slider.onValueChanged.AddListener(v =>
                {
                    reading.text = Mathf.RoundToInt(v * 100) + "%";
                    Sounds.Preview(channel, v);
                    if (channel == ESoundChannel.Sound) soundDirty = true; else musicDirty = true;
                });
                var release = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                release.callback.AddListener(_ => Flush());
                rail.gameObject.AddComponent<EventTrigger>().triggers.Add(release);
            }
            return 174f;
        }

        private float Rules()
        {
            var text = owner.GameInstructions;
            return Paragraph(string.IsNullOrEmpty(text) ? "common.na" : text, 0);
        }
    }
}
