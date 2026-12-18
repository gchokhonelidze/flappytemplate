using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // What auto is told before it starts. Simple is how many rounds, and nothing else; advanced is what a loss and a win do to
    // the stake, and when to stop.
    //
    //                 Auto               x
    //   [   Simple    |    Advanced     ]
    //   Number of rounds
    //   [ 10 ] [ 25 ] [ 50 ] [ 75 ]
    //   [ 100 ] [ 500 ] [ 1000 ]
    //   [           Start auto          ]
    //
    // and the other:
    //
    //                 Auto               x
    //   Loss                   Stop (o  )
    //   [ Reset | +% | -% ]       [  4 % ]
    //   [ Every | Streak  ]       [  3   ]
    //   Win                    Stop (o  )
    //   ...
    //   Stop if                     (  o)
    //   Balance under       Balance over
    //   [     0     ]       [     oo    ]
    //   ...
    //   [           Start auto          ]
    //
    // A UiWindow, as wide as the fairness one and drawn in the same sizes and colours - see SlotWindowLook. Made the first time
    // it is opened. An option the game does not show leaves no gap: the window is as big as what is in it, and one too tall for
    // the screen scrolls as any window does.
    internal class SlotAutoWindow
    {
        private const float FieldWidth = 112f;
        private const float CaptionHeight = 22f;
        private const float Gap = 6f;
        private const int Across = 4;

        private class Section
        {
            public RoundedBox Plate;
            public TextMeshProUGUI Caption;
            public SlotAutoRule Rule;
            public readonly SlotWindowLook.Toggle Stop = new SlotWindowLook.Toggle();
            public readonly SlotWindowLook.Choice[] Changes = { new SlotWindowLook.Choice(), new SlotWindowLook.Choice(), new SlotWindowLook.Choice() };
            public readonly SlotWindowLook.Field Percent = new SlotWindowLook.Field();
            public readonly SlotWindowLook.Choice Every = new SlotWindowLook.Choice();
            public readonly SlotWindowLook.Choice Streak = new SlotWindowLook.Choice();
            public readonly SlotWindowLook.Field Count = new SlotWindowLook.Field();
        }

        private class Limit
        {
            public TextMeshProUGUI Caption;
            public string Key;
            public Func<SlotAutoOptions, bool> Shown;
            public readonly SlotWindowLook.Field Field = new SlotWindowLook.Field();
        }

        private readonly List<Section> sections = new List<Section>();
        private readonly List<Limit> limits = new List<Limit>();
        private readonly SlotWindowLook.Toggle stopIf = new SlotWindowLook.Toggle();
        private readonly SlotWindowLook.Choice simple = new SlotWindowLook.Choice();
        private readonly SlotWindowLook.Choice advanced = new SlotWindowLook.Choice();
        private readonly List<SlotWindowLook.Choice> rounds = new List<SlotWindowLook.Choice>();
        private TextMeshProUGUI roundsCaption;
        public Func<decimal> Stake;
        public Func<decimal, string> Format;
        private RoundedBox modes;
        private TextMeshProUGUI totalCaption, total;

        private RectTransform root;
        private UiWindow window;
        private Button start;
        private TextMeshProUGUI startText;
        private RectTransform limitHolder;

        private SlotAuto auto;
        private Action begin;
        private float placedFor;
        private int openedAt;
        private int typedAt;
        private SlotKeyRing keyRing;

        public bool IsOpen => window != null && window.IsOpen;

        public RectTransform Root => root;
        public SlotPopover Popover { get; } = new SlotPopover();

        public void Build(Transform parent, SlotAuto rules, Action onStart)
        {
            auto = rules;
            begin = onStart;
            root = UiWindowParts.Rect(parent, "Auto Panel");
            root.SetAsLastSibling();
        }

        private void Make()
        {
            if (window != null)
                return;

            window = SlotWindowLook.Window(root, SlotWindowLook.WideWidth);
            window.Title = "slot.auto";
            SlotWindowLook.Outside(window, Close);

            var content = window.Content;
            keyRing = new SlotKeyRing(content, 3f);
            modes = UiWindowParts.Box(content, "Mode rail");
            modes.raycastTarget = false;
            modes.transform.SetAsFirstSibling();
            totalCaption = SlotWindowLook.Label(content, "Total caption", 14, TextAlignmentOptions.Left, SlotClassic.Muted);
            total = SlotWindowLook.Label(content, "Total", 16, TextAlignmentOptions.Right, UiSlotSkin.Accent, true);
            simple.Build(content, "Simple", () => Mode(false));
            advanced.Build(content, "Advanced", () => Mode(true));
            roundsCaption = SlotWindowLook.Label(content, "Rounds Caption", SlotWindowLook.CaptionSize, TextAlignmentOptions.Left, SlotWindowLook.CaptionColor);
            sections.Clear();
            sections.Add(BuildSection(content, "Loss", auto.Loss));
            sections.Add(BuildSection(content, "Win", auto.Win));

            limitHolder = UiWindowParts.Rect(content, "Limits");
            stopIf.Build(limitHolder, "Stop If", SlotWindowLook.LabelSize, SlotWindowLook.LabelColor, TextAlignmentOptions.Left, () =>
            {
                auto.StopIf = !auto.StopIf;
                Refresh();
            });

            limits.Clear();
            AddLimit("Balance Under", "slot.balance_under", false, false, o => o.BalanceUnder, () => auto.BalanceUnder, v => auto.BalanceUnder = v);
            AddLimit("Balance Over", "slot.balance_over", !Popover.Enabled, false, o => o.BalanceOver, () => auto.BalanceOver, v => auto.BalanceOver = v);
            AddLimit("Bet Over", "slot.bet_over", !Popover.Enabled, false, o => o.BetOver, () => auto.BetOver, v => auto.BetOver = v);
            AddLimit("Number Of Bets", "slot.bets", true, true, o => o.NumberOfBets, () => auto.NumberOfBets, v => auto.NumberOfBets = Whole(v));

            start = SlotWindowLook.Button(content, "Start", true, out startText);
            UiSlotParts.On(start, () =>
            {
                Close();
                begin();
            });

            Relabel();
        }

        private void Mode(bool toAdvanced)
        {
            auto.Advanced = toAdvanced;
            Arrange();
            Refresh();
            window.ScrollToTop();
        }

        private void Supply()
        {
            int wanted = auto.Options.HasSimple ? auto.Options.Rounds.Length : 0;
            while (rounds.Count < wanted)
            {
                int index = rounds.Count;
                var choice = new SlotWindowLook.Choice();
                choice.Build(window.Content, "Rounds " + index.ToString(CultureInfo.InvariantCulture), () =>
                {
                    auto.Rounds = auto.Options.Rounds[index];
                    Refresh();
                });
                rounds.Add(choice);
            }

            // One of those that are offered, always: the first until the player has said.
            if (wanted > 0 && Array.IndexOf(auto.Options.Rounds, auto.Rounds) < 0)
                auto.Rounds = auto.Options.Rounds[0];
        }

        private Section BuildSection(Transform parent, string name, SlotAutoRule rule)
        {
            var section = new Section { Rule = rule };
            section.Plate = UiWindowParts.Box(parent, name);
            SlotWindowLook.Card(section.Plate);
            var plate = section.Plate.transform;

            section.Caption = SlotWindowLook.Label(plate, "Caption", SlotWindowLook.LabelSize, TextAlignmentOptions.Left,
                rule == auto.Win ? SlotWindowLook.Positive : SlotWindowLook.Negative);
            section.Stop.Build(plate, "Stop", SlotWindowLook.CaptionSize, SlotWindowLook.CaptionColor, TextAlignmentOptions.Right, () =>
            {
                rule.Stop = !rule.Stop;
                Refresh();
            });

            var names = new[] { "Reset", "Increase", "Decrease" };
            for (int i = 0; i < names.Length; i++)
            {
                var change = (ESlotAutoChange)i;
                section.Changes[i].Build(plate, names[i], () =>
                {
                    rule.Change = change;
                    Refresh();
                });
            }

            section.Percent.Build(plate, "Percent", false, "%");
            section.Percent.Read = () => rule.Percent.ToString("0.##", CultureInfo.InvariantCulture);
            section.Percent.Write = value => rule.Percent = value;

            section.Every.Build(plate, "Every", () =>
            {
                rule.Streak = false;
                Refresh();
            });
            section.Streak.Build(plate, "Streak", () =>
            {
                rule.Streak = true;
                Refresh();
            });

            section.Count.Build(plate, "Count", true, string.Empty);
            section.Count.Read = () => rule.Every.ToString(CultureInfo.InvariantCulture);
            section.Count.Write = value => rule.Every = Whole(value);
            return section;
        }

        private void AddLimit(string name, string key, bool endless, bool whole, Func<SlotAutoOptions, bool> shown, Func<decimal> read, Action<decimal> write)
        {
            var limit = new Limit { Key = key, Shown = shown };
            limit.Caption = SlotWindowLook.Label(limitHolder, name + " Caption", SlotWindowLook.CaptionSize, TextAlignmentOptions.Left, SlotWindowLook.CaptionColor);
            limit.Field.Endless = endless;
            limit.Field.Empty = endless ? null : "0";
            limit.Field.Build(limitHolder, name, whole, string.Empty);
            limit.Field.Read = () =>
            {
                decimal value = read();
                return value > 0m ? SlotWindowLook.Text(value) : string.Empty;
            };
            limit.Field.Write = v => { write(v); if (Popover.Enabled) UpdateStart(); };
            limits.Add(limit);
        }

        private static int Whole(decimal value) => (int)Math.Min(1000000m, decimal.Truncate(value));

        // ------------------------------------------------------------------ opening

        public void Open()
        {
            Make();
            Popover.Prepare(window);
            window.Title = Popover.Enabled && Translator.Locale == ELocale.en_US ? "Autoplay" : "slot.auto";
            SlotWindowLook.Start(start, startText, Popover.Enabled);
            openedAt = Time.frameCount;
            keyRing.Hide();
            Arrange();
            Refresh();
            window.ScrollToTop();
            window.Open();
        }

        public void Close()
        {
            keyRing?.Hide();
            if (window != null && window.IsOpen)
                window.Close();
        }

        /// <summary>Reads the keys. Every frame while it is open.</summary>
        public void Update()
        {
            if (!IsOpen)
                return;

            // The scrollbar comes and goes with the screen, and takes its room with it.
            if (!Mathf.Approximately(placedFor, SlotWindowLook.Inner(window)))
                Arrange();

            bool typing = false;
            foreach (var section in sections)
                typing |= section.Percent.Focused || section.Count.Focused;
            foreach (var limit in limits)
            {
                typing |= limit.Field.Focused;
                limit.Field.Update();
            }

            if (typing)
                typedAt = Time.frameCount;

            var keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedAt)
                return;

            // Tab and Enter, also while a box has the keys.
            if (keyRing.Update(Stops))
                return;

            // The press that ends an edit is not one more: by now the field has already let go of the keyboard.
            if (Time.frameCount - typedAt <= 1)
                return;

            if (keyboard.escapeKey.wasPressedThisFrame)
                Close();
            else if (SlotKeyRing.Live && keyRing.On == null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                start.onClick.Invoke();
        }

        // What Tab goes through, in the order it is read. What is hidden or greyed is passed over.
        private void Stops(List<Selectable> into)
        {
            into.Add(simple.Button);
            into.Add(advanced.Button);
            foreach (var choice in rounds)
                into.Add(choice.Button);

            foreach (var section in sections)
            {
                into.Add(section.Stop.Button);
                foreach (var change in section.Changes)
                    into.Add(change.Button);
                into.Add(section.Percent.Input);
                into.Add(section.Every.Button);
                into.Add(section.Streak.Button);
                into.Add(section.Count.Input);
            }

            into.Add(stopIf.Button);
            foreach (var limit in limits)
                into.Add(limit.Field.Input);
            into.Add(start);
        }

        // ------------------------------------------------------------------ arranging

        private void Arrange()
        {
            Supply();
            if (Popover.Enabled) Popover.AutoWidth(auto.IsSimple);
            SlotClassic.WindowType(window, Popover.Enabled);
            SlotWindowLook.Fit(window, Place(SlotWindowLook.Inner(window)));

            // Scrolling or not is only known now, and it is told in the width.
            float inner = SlotWindowLook.Inner(window);
            if (!Mathf.Approximately(placedFor, inner))
                Place(inner);
        }

        // Answers with how tall it all is.
        private float Place(float inner)
        {
            placedFor = inner;

            float y = 0f;
            bool plain = auto.IsSimple;
            bool both = auto.Options.HasSimple && auto.Options.HasAdvanced;
            SlotWindowLook.Show(modes, Popover.Enabled && both);
            SlotWindowLook.Show(totalCaption, Popover.Enabled && plain);
            SlotWindowLook.Show(total, Popover.Enabled && plain);
            SlotWindowLook.Show(simple.Button, both);
            SlotWindowLook.Show(advanced.Button, both);
            if (Popover.Enabled)
                return ClassicBody(inner, both, plain);
            if (both)
            {
                float each = (inner - Gap) * 0.5f;
                UiSlotParts.Place(simple.Button, 0f, y, each, SlotWindowLook.ControlHeight);
                UiSlotParts.Place(advanced.Button, each + Gap, y, each, SlotWindowLook.ControlHeight);
                y += SlotWindowLook.ControlHeight + SlotWindowLook.SectionGap;
            }

            y += PlaceRounds(y, inner, plain);

            foreach (var section in sections)
            {
                bool on = !plain && auto.Options.Rules && (section.Rule == auto.Win ? auto.Options.OnWin : auto.Options.OnLoss);
                SlotWindowLook.Show(section.Plate, on);
                if (on)
                    y += PlaceSection(section, y, inner) + SlotWindowLook.SectionGap;
            }

            y += PlaceLimits(y, inner, !plain);

            UiSlotParts.Place(start, 0f, y, inner, SlotWindowLook.ButtonHeight);
            return y + SlotWindowLook.ButtonHeight;
        }

        private float ClassicBody(float w, bool both, bool plain)
        {
            var opts = auto.Options;
            float y = 0;
            if (both)
            {
                UiSlotParts.Pill(modes, new Color32(14,15,18,255), 12f);
                UiSlotParts.Place(modes, 0, 0, w, 40);
                UiSlotParts.Place(simple.Button, 4, 4, w / 2 - 4, 32);
                UiSlotParts.Place(advanced.Button, w / 2, 4, w / 2 - 4, 32);
                y = 40;
            }
            SlotWindowLook.Show(roundsCaption, plain);
            for (int i = 0; i < rounds.Count; i++)
            {
                bool on = plain && i < opts.Rounds.Length;
                SlotWindowLook.Show(rounds[i].Button, on);
                if (!on) continue;
                float step = (w + 6) / 4;
                UiSlotParts.Place(rounds[i].Button, i % 4 * step, y + 38 + i / 4 * 48, step - 6, 42);
            }
            if (plain)
            {
                roundsCaption.color = SlotClassic.Muted;
                roundsCaption.fontSizeMax = 13;
                UiSlotParts.Place(roundsCaption, 0, y + 13, w, 17);
                y += 32 + Mathf.CeilToInt(opts.Rounds.Length / 4f) * 48;
                UiSlotParts.Place(totalCaption, 0, y, w / 3, 41);
                UiSlotParts.Place(total, w / 3, y, 2 * w / 3, 41);
                y += 41;
            }
            else y += 8;
            bool columns = w >= 550 && opts.OnWin && opts.OnLoss;
            float cardWidth = columns ? (w - 10) / 2 : w;
            int cardIndex = 0;
            foreach (var section in sections)
            {
                bool visible = !plain && opts.Rules && (section.Rule == auto.Win ? opts.OnWin : opts.OnLoss);
                SlotWindowLook.Show(section.Plate, visible);
                if (!visible) continue;
                float inner = cardWidth - 20;
                UiSlotParts.Pill(section.Plate, new Color32(16,17,21,255), 12);
                section.Caption.fontSizeMax = 14;
                UiSlotParts.Place(section.Caption, 10, 10, inner * .45f, 24);
                SlotWindowLook.Show(section.Stop.Button, opts.Stop);
                section.Stop.Place(10 + inner * .45f, 10, inner * .55f, 24, true);
                float at = 42;
                SlotWindowLook.Show(section.Percent.Well, opts.Changes);
                Segments(10, at, inner - 86, section.Changes, i => opts.Changes && auto.Shown((ESlotAutoChange)i), i => i == 0 ? 1.6f : 1, 32);
                if (opts.Changes)
                {
                    section.Percent.Place(cardWidth - 88, at, 78, 32, true);
                    at += 40;
                }
                SlotWindowLook.Show(section.Count.Well, opts.Every);
                Segments(10, at, inner - 86, new[] {section.Every, section.Streak}, i => opts.Every && (i == 0 || opts.Streak), i => 1, 32);
                if (opts.Every)
                {
                    section.Count.Place(cardWidth - 88, at, 78, 32, true);
                    at += 40;
                }
                UiSlotParts.Place(section.Plate, columns ? cardIndex * (cardWidth + 10) : 0, y, cardWidth, at + 2);
                if (!columns || cardIndex > 0) y += at + 12;
                cardIndex++;
            }
            int n = plain ? 0 : opts.Limits;
            SlotWindowLook.Show(limitHolder, n != 0);
            if (n > 0)
            {
                SlotWindowLook.Show(stopIf.Button, n > 1);
                stopIf.Place(0, 2, w, 24, true);
                int i = 0;
                float top = n > 1 ? 34 : 0;
                int across = Math.Min(w >= 550 ? 4 : 2, n);
                float cell = (w + 8) / across;
                foreach (var limit in limits)
                {
                    bool on = limit.Shown(opts);
                    SlotWindowLook.Show(limit.Caption, on);
                    SlotWindowLook.Show(limit.Field.Well, on);
                    if (!on) continue;
                    float x = i % across * cell, yy = top + i / across * 60;
                    limit.Caption.fontSizeMax = 13;
                    limit.Caption.color = SlotClassic.Muted;
                    UiSlotParts.Place(limit.Caption, x, yy, cell - 8, 16);
                    limit.Field.Place(x, yy + 20, cell - 8, 32, true);
                    i++;
                }
                float height = top + ((n + across - 1) / across) * 60 - 8;
                UiSlotParts.Place(limitHolder, 0, y, w, height);
                y += height + 12;
            }
            UiSlotParts.Place(start, 0, y, w, 42);
            return y + 42;
        }

        private float PlaceSection(Section section, float y, float width)
        {
            var options = auto.Options;
            float pad = SlotWindowLook.CardPadding;
            float inner = width - pad * 2f;
            float control = SlotWindowLook.ControlHeight;
            float gap = SlotWindowLook.RowGap;
            float row = SlotWindowLook.SwitchSize.y;
            float at = pad;

            UiSlotParts.Place(section.Caption, pad, at, inner * 0.45f, row);
            SlotWindowLook.Show(section.Stop.Button, options.Stop);
            section.Stop.Place(pad + inner * 0.45f, at, inner * 0.55f, row);
            at += row + gap;

            bool changes = options.Changes;
            SlotWindowLook.Show(section.Percent.Well, changes);
            Segments(pad, at, inner - FieldWidth - gap, section.Changes, i => changes && auto.Shown((ESlotAutoChange)i), i => i == 0 ? 1.6f : 1f);
            if (changes)
            {
                section.Percent.Place(pad + inner - FieldWidth, at, FieldWidth, control);
                at += control + gap;
            }

            SlotWindowLook.Show(section.Count.Well, options.Every);
            var conditions = new[] { section.Every, section.Streak };
            Segments(pad, at, inner - FieldWidth - gap, conditions, i => options.Every && (i == 0 || options.Streak), i => 1f);
            if (options.Every)
            {
                section.Count.Place(pad + inner - FieldWidth, at, FieldWidth, control);
                at += control + gap;
            }

            float height = at + pad - gap;
            UiSlotParts.Place(section.Plate, 0f, y, width, height);
            return height;
        }

        private static void Segments(float x, float y, float width, SlotWindowLook.Choice[] choices, Func<int, bool> shown, Func<int, float> weight, float height = 0)
        {
            const float between = 4f;
            float shares = 0f;
            int count = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                bool on = shown(i);
                SlotWindowLook.Show(choices[i].Button, on);
                if (!on)
                    continue;

                shares += weight(i);
                count++;
            }

            float share = (width - Mathf.Max(0, count - 1) * between) / Mathf.Max(1f, shares);
            for (int i = 0; i < choices.Length; i++)
            {
                if (!shown(i))
                    continue;

                UiSlotParts.Place(choices[i].Button, x, y, share * weight(i), height > 0 ? height : SlotWindowLook.ControlHeight);
                x += share * weight(i) + between;
            }
        }

        private float PlaceRounds(float y, float inner, bool shown)
        {
            SlotWindowLook.Show(roundsCaption, shown);
            int count = shown ? auto.Options.Rounds.Length : 0;
            float row = SlotWindowLook.ControlHeight;
            float wide = (inner - Gap * (Across - 1)) / Across;
            float top = y + CaptionHeight + SlotWindowLook.CaptionGap;
            UiSlotParts.Place(roundsCaption, 0f, y, inner, CaptionHeight);

            for (int i = 0; i < rounds.Count; i++)
            {
                SlotWindowLook.Show(rounds[i].Button, i < count);
                if (i < count)
                    UiSlotParts.Place(rounds[i].Button, i % Across * (wide + Gap), top + i / Across * (row + Gap), wide, row);
            }

            return shown ? top - y + Mathf.CeilToInt(count / (float)Across) * (row + Gap) - Gap + SlotWindowLook.SectionGap + 4f : 0f;
        }

        private float PlaceLimits(float y, float inner, bool shown)
        {
            int count = shown ? auto.Options.Limits : 0;
            SlotWindowLook.Show(limitHolder, count > 0);
            if (count == 0)
                return 0f;

            float control = SlotWindowLook.ControlHeight;
            float gap = SlotWindowLook.RowGap;
            float at = 0f;

            SlotWindowLook.Show(stopIf.Button, count > 1);
            if (count > 1)
            {
                stopIf.Place(0f, 0f, inner, SlotWindowLook.SwitchSize.y);
                at += SlotWindowLook.SwitchSize.y + gap;
            }

            int across = Mathf.Min(2, count);
            float cell = (inner - (across - 1) * gap) / across;
            float tall = CaptionHeight + SlotWindowLook.CaptionGap + control;
            int placed = 0;
            foreach (var limit in limits)
            {
                bool on = limit.Shown(auto.Options);
                SlotWindowLook.Show(limit.Caption, on);
                SlotWindowLook.Show(limit.Field.Well, on);
                if (!on)
                    continue;

                // One alone has its name beside it.
                if (count == 1)
                {
                    UiSlotParts.Place(limit.Caption, 0f, 0f, inner * 0.5f - 8f, control);
                    limit.Field.Place(inner * 0.5f, 0f, inner * 0.5f, control);
                    at = control;
                    continue;
                }

                int column = placed % across;
                bool last = placed == count - 1 && column == 0;
                float width = last ? inner : cell;
                float x = column * (cell + gap);
                float top = at + placed / across * (tall + gap);
                UiSlotParts.Place(limit.Caption, x, top, width, CaptionHeight);
                limit.Field.Place(x, top + CaptionHeight + SlotWindowLook.CaptionGap, width, control);
                placed++;
            }

            if (count > 1)
                at += Mathf.CeilToInt(count / (float)across) * (tall + gap) - gap;

            UiSlotParts.Place(limitHolder, 0f, y, inner, at);
            return at + SlotWindowLook.SectionGap;
        }

        // ------------------------------------------------------------------ writing

        public void Relabel()
        {
            if (window == null)
                return;

            startText.text = Translator.T("slot.auto_start");
            simple.Text.text = Translator.T("slot.simple");
            advanced.Text.text = Translator.T("slot.advanced");
            roundsCaption.text = Translator.T("slot.rounds");
            stopIf.Text.text = Translator.T("slot.stop_if");

            foreach (var section in sections)
            {
                section.Caption.text = Translator.T(section.Rule == auto.Win ? "slot.win" : "slot.loss");
                section.Stop.Text.text = Translator.T("slot.stop");
                section.Changes[0].Text.text = Translator.T("slot.reset");
                section.Changes[1].Text.text = "+%";
                section.Changes[2].Text.text = "–%";
                section.Every.Text.text = Translator.T("slot.every");
                section.Streak.Text.text = Translator.T("slot.streak");
            }

            foreach (var limit in limits)
                limit.Caption.text = Translator.T(limit.Key);
        }

        private void UpdateStart()
        {
            int count = auto.IsSimple ? auto.Rounds : auto.Limited && auto.Options.NumberOfBets ? auto.NumberOfBets : 0;
            startText.text = count > 0 ? Translator.Format("slot.start_spins", count) :
                Translator.Locale == ELocale.en_US ? "Start autoplay" : Translator.T("slot.auto_start");
        }

        private void Refresh()
        {
            var options = auto.Options;
            simple.Paint(auto.IsSimple, Popover.Enabled, true);
            advanced.Paint(!auto.IsSimple, Popover.Enabled, true);
            if (Popover.Enabled)
            {
                roundsCaption.text = Translator.Locale == ELocale.en_US ? "Number of spins" : Translator.T("slot.rounds");
                totalCaption.text = Translator.Label("Total bet");
                total.color = UiSlotSkin.Accent;
                total.text = Format(Stake() * auto.Rounds);
                UpdateStart();
            }
            for (int i = 0; i < rounds.Count && options.HasSimple && i < options.Rounds.Length; i++)
            {
                rounds[i].Text.text = options.Rounds[i].ToString(CultureInfo.InvariantCulture);
                rounds[i].Paint(options.Rounds[i] == auto.Rounds, Popover.Enabled);
            }

            foreach (var section in sections)
            {
                var rule = section.Rule;
                var change = auto.ChangeOf(rule);
                section.Caption.color = rule == auto.Win
                    ? (Popover.Enabled ? UiSlotSkin.Accent : SlotWindowLook.Positive)
                    : Popover.Enabled ? new Color32(255,152,154,255) : SlotWindowLook.Negative;

                section.Stop.Show(rule.Stop, Popover.Enabled);

                // Stopping leaves nothing for the stake to do.
                bool live = !(options.Stop && rule.Stop);
                for (int i = 0; i < section.Changes.Length; i++)
                {
                    section.Changes[i].Paint((int)change == i, Popover.Enabled);
                    SlotWindowLook.Enable(section.Changes[i].Button, live);
                }

                section.Percent.Enable(live && change != ESlotAutoChange.Reset);
                section.Percent.Show();

                section.Every.Paint(!options.Streak || !rule.Streak, Popover.Enabled);
                section.Streak.Paint(rule.Streak, Popover.Enabled);
                section.Count.Show();
            }

            stopIf.Show(auto.StopIf, Popover.Enabled);

            foreach (var limit in limits)
            {
                limit.Field.Enable(auto.Limited);
                limit.Field.Show();
            }
        }
    }
}
