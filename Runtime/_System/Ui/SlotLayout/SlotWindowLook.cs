using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // What the page's own windows are made of: All in?, the free spins' and auto's. They are the same UiWindow the sound,
    // fairness and statistics windows are, so the panel, the title, the close button, how big a unit is on screen, how wide
    // they may be, how they scroll and how they open are those windows' - and what is in them is drawn at the sizes and in the
    // colours of those windows' own styles, read from them rather than written down again here.
    //
    // A game's skin is not on them, as it is not on those: whichever window a player opens looks like the last.
    internal static class SlotWindowLook
    {
        private static readonly FairnessWindowStyle Fairness = new FairnessWindowStyle();
        private static readonly SoundWindowStyle Sound = new SoundWindowStyle();
        private static readonly StatisticsWindowStyle Statistics = new StatisticsWindowStyle();

        /// <summary>What the window's content is inset by, left and right, with the panel's border.</summary>
        public const float Sides = 42f;

        public static float WideWidth => FairnessWindow.DefaultWidth;

        public static float AskWidth => SoundWindow.DefaultWidth;

        // ------------------------------------------------------------------ sizes

        /// <summary>A figure the window is about, as big as its title.</summary>
        public const float FigureSize = 26f;

        public static float LabelSize => Sound.LabelSize;
        public static float CaptionSize => Fairness.CaptionSize;
        public static float ChoiceSize => Statistics.TabSize;
        public static float ButtonSize => Fairness.ButtonTextSize;
        public static float ButtonHeight => Fairness.RandomizeHeight;
        public static float SectionGap => Sound.SectionGap;
        public static float CardPadding => Sound.CardPadding;
        public static float RowGap => Sound.RowGap;
        public static float CaptionGap => Fairness.CaptionGap;
        public static Vector2 SwitchSize => Sound.SwitchSize;

        /// <summary>A row of choices, or a field.</summary>
        public static float ControlHeight => Statistics.TabHeight;

        // ------------------------------------------------------------------ colours

        public static Color LabelColor => Sound.LabelColor;
        public static Color CaptionColor => Fairness.CaptionColor;
        public static Color Positive => Statistics.PositiveColor;
        public static Color Negative => Statistics.NegativeColor;

        /// <summary>Round the button Enter presses.</summary>
        public static readonly Color Focus = new Color(1f, 1f, 1f, 0.85f);

        private static readonly Color Dark = new Color(0.03f, 0.13f, 0.06f);

        // ------------------------------------------------------------------ the window

        /// <summary>A window under a rect of its own, so that it has a backdrop of its own. Found if it is already there.</summary>
        public static UiWindow Window(RectTransform root, float width)
        {
            var found = UiWindowParts.Find<UiWindow>(root, "Window");
            if (found == null)
                found = UiWindowBuilder.Create(root, "Window").Size(width, 300f).Fixed().Backdrop(false).Done();

            found.EnsureBuilt();
            found.ApplyLayout();
            return found;
        }

        /// <summary>A press on the sheet behind it, which the window itself only closes on.</summary>
        public static void Outside(UiWindow window, UnityEngine.Events.UnityAction action)
        {
            var sheet = window.Backdrop != null ? window.Backdrop.GetComponent<Button>() : null;
            if (sheet == null)
                return;

            sheet.onClick.RemoveListener(action);
            sheet.onClick.AddListener(action);
        }

        /// <summary>The room there is for what is in it, the scrollbar's taken off while it is scrolling.</summary>
        public static float Inner(UiWindow window)
        {
            float width = window.Rect.sizeDelta.x - (window.ShowScrollbar ? Sides : window.ContentPaddingLeft + window.ContentPaddingRight);
            if (window.IsScrolling && window.ShowScrollbar)
                width -= window.ScrollbarWidth + Mathf.Max(0f, window.ScrollbarInset);
            return width;
        }

        /// <summary>As tall as what is in it, or as the screen lets it be and scrolling.</summary>
        public static void Fit(UiWindow window, float body) =>
            window.FitTo(window.ChromeHeight + window.ContentPaddingTop + window.ContentPaddingBottom + body);

        // ------------------------------------------------------------------ what is in it

        public static TextMeshProUGUI Label(Transform parent, string name, float size, TextAlignmentOptions align, Color color, bool bold = false)
        {
            var label = UiSlotParts.Label(parent, name, size, align, bold);
            label.color = color;
            return label;
        }

        /// <summary>A button with a word on it. The one that goes ahead is in the colour of a switch that is on.</summary>
        public static Button Button(Transform parent, string name, bool ahead, out TextMeshProUGUI text)
        {
            var button = UiSlotParts.Button(parent, name);
            text = Label(button.transform, "Label", ButtonSize, TextAlignmentOptions.Center, ahead ? Dark : Fairness.ButtonTextColor, ahead);
            UiWindowParts.Stretch(text.rectTransform, 8f, 2f, 8f, 2f);
            Dress(button, ahead ? Sound.SwitchOnFill : Fairness.ButtonFill, Fairness.ButtonCornerRadius);
            return button;
        }

        public static void Start(Button button, TextMeshProUGUI label, bool classic)
        {
            UiSlotParts.PressWave(button, !classic);
            Dress(button, classic ? Color.clear : Sound.SwitchOnFill, classic ? 12f : Fairness.ButtonCornerRadius);
            if (classic) label.fontSizeMax = 15f;
            label.color = classic ? UiSlotSkin.Accent : Dark;
            if (!classic)
                return;
            var box = button.GetComponent<RoundedBox>();
            box.SetBorderSize(2f);
            box.SetBorderColor(UiSlotSkin.Accent);
        }

        private static void Dress(Button button, Color fill, float radius)
        {
            var box = button.GetComponent<RoundedBox>();
            UiSlotParts.Pill(box, fill, radius);
            button.targetGraphic = box;
        }

        /// <summary>A card, as a channel of the sound window is in.</summary>
        public static void Card(RoundedBox box)
        {
            UiSlotParts.Pill(box, Sound.CardFill, Sound.CardCornerRadius);
            box.SetBorderSize(Sound.CardBorderSize);
            box.SetBorderColor(Sound.CardBorder);
            box.raycastTarget = false;
        }

        /// <summary>The fairness window's box, for a value that is only shown.</summary>
        public static void Well(RoundedBox box) => UiSlotParts.Pill(box, Fairness.InputFill, Fairness.InputCornerRadius);

        // One of a few, side by side: the statistics window's tabs, and the one that is chosen in the colour of a switch that
        // is on. The tabs' own wash is enough to tell which of two pages is being read, and too little to tell what auto will
        // do with the player's money.
        public class Choice
        {
            public Button Button;
            public TextMeshProUGUI Text;

            public void Build(Transform parent, string name, UnityEngine.Events.UnityAction pressed)
            {
                Button = UiSlotParts.Button(parent, name);
                Text = Label(Button.transform, "Label", ChoiceSize, TextAlignmentOptions.Center, Color.white);
                UiWindowParts.Stretch(Text.rectTransform, 6f, 2f, 6f, 2f);
                UiSlotParts.On(Button, pressed);
            }

            public void Paint(bool active, bool classic = false, bool mode = false)
            {
                UiSlotParts.PressWave(Button, !classic);
                if (classic)
                {
                    var accent = UiSlotSkin.Accent;
                    Dress(Button, mode ? (active ? UiSlotSkin.Raised : Color.clear) :
                        active ? Color.Lerp(UiSlotSkin.Popover, accent, .14f) : UiSlotSkin.Raised, 9f);
                    var box = Button.GetComponent<RoundedBox>();
                    box.SetBorderSize(active && !mode ? 1.5f : 0f);
                    Text.fontSizeMax = Button.GetComponent<RectTransform>().rect.height < 35 && !mode ? 13f : 14f;
                    box.SetBorderColor(accent);
                    Text.color = active ? accent : mode ? SlotClassic.Muted : SlotClassic.Paper;
                    Text.fontStyle = FontStyles.Bold;
                    return;
                }
                Dress(Button, active ? Sound.SwitchOnFill : Statistics.TabIdleFill, Statistics.TabCornerRadius);
                Text.color = active ? Dark : Statistics.TabIdleText;
                Text.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        // A word and the sound window's switch, pressed anywhere on either.
        public class Toggle
        {
            public Button Button;
            public TextMeshProUGUI Text;
            private RoundedBox track;
            private RoundedBox knob;
            private UiRipple wave;
            private bool shown;

            public void Build(Transform parent, string name, float size, Color color, TextAlignmentOptions align, UnityEngine.Events.UnityAction pressed)
            {
                Button = UiSlotParts.Button(parent, name);
                UiSlotParts.Pill(Button.GetComponent<RoundedBox>(), Color.clear, 0f);

                Text = Label(Button.transform, "Label", size, align, color);
                track = UiWindowParts.Box(Button.transform, "Track");
                track.raycastTarget = false;
                knob = UiWindowParts.Box(track.transform, "Knob");
                knob.raycastTarget = false;

                wave = track.GetComponent<UiRipple>();
                UiSlotParts.On(Button, () =>
                {
                    pressed();
                    if (wave != null && wave.enabled)
                        wave.Play(shown ? Sound.SwitchOnFill : new Color(1f, 1f, 1f, 0.5f));
                });
            }

            public void Place(float x, float y, float width, float height, bool classic = false)
            {
                var size = classic ? new Vector2(40,24) : SwitchSize;
                if (classic && height <= 24f)
                {
                    Text.color = SlotClassic.Muted;
                    Text.fontSizeMax = 13f;
                }
                UiSlotParts.Place(Button, x, y, width, height);
                UiSlotParts.Place(Text, 0f, 0f, width - size.x - 12f, height);
                UiSlotParts.Place(track, width - size.x, (height - size.y) * 0.5f, size.x, size.y);
            }

            public void Show(bool on, bool classic = false)
            {
                if (!classic && wave == null)
                {
                    wave = UiRipple.On(track.gameObject);
                    wave.PlayOnPress = false;
                    wave.Spread = Sound.WaveSpread;
                    wave.Duration = Sound.WaveDuration;
                }
                if (wave != null)
                    wave.enabled = !classic;
                shown = on;
                var size = classic ? new Vector2(40,24) : SwitchSize;
                float inset = classic ? 4f : Sound.KnobInset;
                float across = size.y - inset * 2f;
                UiSlotParts.Place(knob, on ? size.x - across - inset : inset, inset, across, across);
                var active = classic ? UiSlotSkin.Accent : Sound.SwitchOnFill;
                UiSlotParts.Pill(track, on ? active : classic ? new Color32(72,73,81,255) : Sound.SwitchOffFill, size.y * 0.5f);
                UiSlotParts.Pill(knob, on && classic ? UiSlotSkin.Popover : Sound.KnobFill, across * 0.5f);
            }
        }

        // The fairness window's box, with a number typed in it - and, while it is empty and nobody is typing in it, what that
        // means: nought, or no limit.
        public class Field
        {
            public RoundedBox Well;
            public TMP_InputField Input;
            public TextMeshProUGUI Suffix;
            public Func<string> Read;
            public Action<decimal> Write;
            public bool Endless;

            /// <summary>What is said while it is empty, where that is not that there is no limit.</summary>
            public string Empty;

            /// <summary>What is kept for the suffix, which is as short as a % or as long as a coin's code.</summary>
            public float SuffixRoom = 24f;

            private GameObject mark;
            private bool compact;

            public bool Focused => Input.isFocused;

            public void Build(Transform parent, string name, bool whole, string suffix)
            {
                Well = UiWindowParts.Box(parent, name);
                Well.raycastTarget = true;
                UiSlotParts.Need<CanvasGroup>(Well.gameObject);
                UiSlotParts.Pill(Well, Fairness.InputFill, Fairness.InputCornerRadius);

                Input = UiSlotParts.Field(Well, whole ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.DecimalNumber);
                Input.characterLimit = 20;
                Input.caretColor = Fairness.CaretColor;
                Input.selectionColor = Fairness.SelectionColor;
                Input.textComponent.alignment = TextAlignmentOptions.Center;
                Input.textComponent.fontStyle = FontStyles.Normal;
                Input.textComponent.color = Fairness.InputTextColor;
                Input.onEndEdit.AddListener(Typed);
                Suffix = Label(Well.transform, "Suffix", CaptionSize, TextAlignmentOptions.Center, CaptionColor);
                Suffix.text = suffix;
                Suffix.gameObject.SetActive(suffix.Length > 0);

                if (Endless)
                    mark = BuildEndless();
                else if (!string.IsNullOrEmpty(Empty))
                    mark = BuildEmpty();
            }

            private void Typed(string value)
            {
                // Some phones' number pads have a comma where the point should be.
                Write?.Invoke(Math.Abs(SlotBet.Parse((value ?? string.Empty).Replace(',', '.'))));
                Show();
            }

            public void Show()
            {
                Input.SetTextWithoutNotify(Read != null ? Read() : string.Empty);
                Shrink();
                Update();
            }

            // A long number is drawn smaller rather than cut off at both ends.
            private void Shrink()
            {
                float room = Input.textViewport.sizeDelta.x;
                Input.textComponent.enableAutoSizing = false;
                Input.textComponent.fontSize = Mathf.Clamp(room / (Mathf.Max(1, Input.text.Length) * 0.6f), 10f, compact ? 13f : Fairness.InputTextSize);
            }

            // Every frame: a field is not focused yet when it says it has been selected, and nothing says when it is.
            public void Update()
            {
                if (mark == null)
                    return;

                bool on = string.IsNullOrEmpty(Input.text) && !Input.isFocused;
                if (mark.activeSelf != on)
                    mark.SetActive(on);
            }

            public void Place(float x, float y, float width, float height, bool classic = false)
            {
                compact = classic;
                if (classic)
                {
                    UiSlotParts.Pill(Well, UiSlotSkin.Raised, 8);
                    Input.textComponent.color = UiSlotSkin.Accent;
                    Input.caretColor = UiSlotSkin.Accent;
                    SuffixRoom = 13;
                    Suffix.fontSizeMax = 12f;
                    Suffix.color = SlotClassic.Muted;
                    if (mark != null && mark.TryGetComponent<TextMeshProUGUI>(out var placeholder))
                    {
                        placeholder.text = Translator.T("slot.off");
                        placeholder.fontSizeMax = 13f;
                    }
                    else if (mark != null)
                        mark.transform.localScale = Vector3.one * .42f;
                }
                UiSlotParts.Place(Well, x, y, width, height);
                float room = Suffix.gameObject.activeSelf ? SuffixRoom : 0f;
                UiSlotParts.Place(Input.textViewport, 8f, 2f, width - 16f - room, height - 4f);
                UiSlotParts.Place(Suffix, width - room - 8f, 0f, room, height);
                Shrink();
            }

            // Drawn, since a font need not have the sign.
            private GameObject BuildEndless()
            {
                var holder = UiWindowParts.Rect(Well.transform, "Endless");
                UiWindowParts.Pin(holder, Middle, new Vector2(34f, 17f), Vector2.zero);
                Ring(holder, "A", -7.2f);
                Ring(holder, "B", 7.2f);
                return holder.gameObject;
            }

            private GameObject BuildEmpty()
            {
                var label = Label(Well.transform, "Empty", Fairness.InputTextSize, TextAlignmentOptions.Center, Fairness.InputPlaceholderColor);
                UiWindowParts.Stretch(label.rectTransform, 8f, 2f, 8f, 2f);
                label.text = Empty;
                return label.gameObject;
            }

            private static void Ring(RectTransform holder, string name, float x)
            {
                var ink = Fairness.InputPlaceholderColor;
                var ring = UiWindowParts.Box(holder, name);
                UiWindowParts.Pin(ring.rectTransform, Middle, new Vector2(17f, 17f), new Vector2(x, 0f));
                UiSlotParts.Pill(ring, new Color(ink.r, ink.g, ink.b, 0f), 8.5f);
                ring.SetBorderSize(2.5f);
                ring.SetBorderColor(ink);
                ring.raycastTarget = false;
            }

            public void Enable(bool usable)
            {
                if (Input.interactable != usable)
                    Input.interactable = usable;
                Fade(Well, usable);
            }
        }

        public static void Enable(Button button, bool usable)
        {
            if (button.interactable != usable)
                button.interactable = usable;
            Fade(button, usable);
        }

        private static void Fade(Component part, bool usable)
        {
            var group = part.GetComponent<CanvasGroup>();
            float alpha = usable ? 1f : 0.45f;
            if (group != null && !Mathf.Approximately(group.alpha, alpha))
                group.alpha = alpha;
        }

        public static void Show(Component part, bool on)
        {
            if (part.gameObject.activeSelf != on)
                part.gameObject.SetActive(on);
        }

        public static string Text(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    }
}
