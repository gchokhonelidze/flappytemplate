using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // What a press on the bet opens: everything about the stake, and the game's own settings under it.
    //
    //              Bet amount          x
    //   [ 1/2 ] [    2.00    USD ] [ x2 ]
    //   [     Min     ] [      Max      ]
    //   Bet levels
    //   [ 0.5 ] [  1  ] [  2  ] [  5  ]
    //   [ 10  ] [ 25  ] [ 50  ]
    //   Lines            [ - ]  10  [ + ]
    //   [              OK              ]
    //
    // Whatever is pressed is the stake from then on; OK only closes it. Drawn as the page's other windows are - see
    // SlotWindowLook - and made the first time it is opened.
    internal class SlotBetWindow
    {
        private const int Across = 4;
        private const float Gap = 6f;
        private const float HalfWidth = 72f;
        private const float StepWidth = 56f;
        private const float CaptionHeight = 22f;

        private class Step
        {
            public RectTransform Holder;
            public TextMeshProUGUI Caption;
            public Button Less;
            public Button More;
            public RoundedBox Well;
            public TextMeshProUGUI Value;
        }

        private readonly List<SlotWindowLook.Choice> levels = new List<SlotWindowLook.Choice>();
        private readonly List<Step> steps = new List<Step>();
        private readonly SlotWindowLook.Field field = new SlotWindowLook.Field();

        private RectTransform root;
        private UiWindow window;
        private RectTransform content;
        private Button half;
        private Button twice;
        private Button min;
        private Button max;
        private Button ok;
        private TextMeshProUGUI minText;
        private TextMeshProUGUI maxText;
        private TextMeshProUGUI okText;
        private TextMeshProUGUI levelsCaption;

        private SlotBet bet;
        private IReadOnlyList<SlotStepper> steppers;
        private Action askMax;
        private string currency = string.Empty;
        private float placedFor;
        private int openedAt;
        private int typedAt;
        private SlotKeyRing keyRing;

        public bool IsOpen => window != null && window.IsOpen;

        public RectTransform Root => root;
        public SlotPopover Popover { get; } = new SlotPopover();

        public void Build(Transform parent, SlotBet rules, IReadOnlyList<SlotStepper> settings, Action onMax)
        {
            bet = rules;
            steppers = settings;
            askMax = onMax;
            root = UiWindowParts.Rect(parent, "Bet Panel");
            root.SetAsLastSibling();
        }

        private void Make()
        {
            if (window != null)
                return;

            window = SlotWindowLook.Window(root, SlotWindowLook.AskWidth);
            window.Title = "slot.bet_amount";
            SlotWindowLook.Outside(window, Close);
            content = window.Content;
            keyRing = new SlotKeyRing(content, 3f);

            half = SlotWindowLook.Button(content, "Half", false, out var halfText);
            halfText.text = "½";
            twice = SlotWindowLook.Button(content, "Double", false, out var twiceText);
            twiceText.text = "×2";
            min = SlotWindowLook.Button(content, "Min", false, out minText);
            max = SlotWindowLook.Button(content, "Max", false, out maxText);
            ok = SlotWindowLook.Button(content, "OK", true, out okText);
            levelsCaption = SlotWindowLook.Label(content, "Levels Caption", SlotWindowLook.CaptionSize, TextAlignmentOptions.Left, SlotWindowLook.CaptionColor);

            field.SuffixRoom = 64f;
            field.Build(content, "Field", false, " ");
            field.Read = () => bet.Text;
            field.Write = value =>
            {
                if (value > 0m)
                    bet.Set(value);
            };

            UiSlotParts.On(half, () => bet.Halve());
            UiSlotParts.On(twice, () => bet.Double());
            UiSlotParts.On(min, () => bet.ToLowest());
            UiSlotParts.On(max, () => askMax());
            UiSlotParts.On(ok, Close);
            Relabel();
        }

        // As many as the server has, however many that is today.
        private void Supply()
        {
            while (levels.Count < bet.Levels.Count)
            {
                int index = levels.Count;
                var choice = new SlotWindowLook.Choice();
                choice.Build(content, "Level " + index.ToString(CultureInfo.InvariantCulture), () =>
                {
                    if (index >= bet.Levels.Count)
                        return;
                    bet.Set(bet.Levels[index]);
                    if (QuickPick)
                        Close();
                });
                levels.Add(choice);
            }

            while (steps.Count < steppers.Count)
            {
                int index = steps.Count;
                var holder = UiWindowParts.Rect(content, "Setting " + index.ToString(CultureInfo.InvariantCulture));
                var step = new Step
                {
                    Holder = holder,
                    Caption = SlotWindowLook.Label(holder, "Caption", SlotWindowLook.LabelSize, TextAlignmentOptions.Left, SlotWindowLook.LabelColor),
                    Less = SlotWindowLook.Button(holder, "Less", false, out var less),
                    More = SlotWindowLook.Button(holder, "More", false, out var more),
                    Well = UiWindowParts.Box(holder, "Value"),
                };
                less.text = "–";
                more.text = "+";
                step.Well.raycastTarget = false;
                SlotWindowLook.Well(step.Well);
                step.Value = SlotWindowLook.Label(step.Well.transform, "Text", SlotWindowLook.ButtonSize, TextAlignmentOptions.Center, SlotWindowLook.LabelColor);
                UiWindowParts.Stretch(step.Value.rectTransform, 6f, 2f, 6f, 2f);
                UiSlotParts.On(step.Less, () => Press(index, false));
                UiSlotParts.On(step.More, () => Press(index, true));
                steps.Add(step);
            }
        }

        private void Press(int index, bool more)
        {
            if (index >= steppers.Count)
                return;

            var action = more ? steppers[index].More : steppers[index].Less;
            action?.Invoke();
        }

        // ------------------------------------------------------------------ opening

        private bool QuickPick => Popover.Enabled && bet.Levels.Count > 0 && steppers.Count == 0;

        public void Open(string code)
        {
            Make();
            Popover.Prepare(window);
            currency = (code ?? string.Empty).ToUpperInvariant();
            field.Suffix.text = currency;
            openedAt = Time.frameCount;
            keyRing.Hide();
            Arrange();
            Refresh();
            window.ScrollToTop();
            window.Open();
        }

        // The setting buttons are created only when the full bet editor opens.
        public void MarkSteps(IReadOnlyList<(Hotkey less, Hotkey more)> keys, Action<Button, Hotkey> mark)
        {
            if (steps.Count < steppers.Count)
                Arrange();
            for (int i = 0; i < keys.Count && i < steps.Count; i++)
            {
                mark(steps[i].Less, keys[i].less);
                mark(steps[i].More, keys[i].more);
            }
        }

        public void Close()
        {
            keyRing?.Hide();
            if (window != null && window.IsOpen)
                window.Close();
        }

        /// <summary>Reads the keys, and follows the settings. Every frame while it is open.</summary>
        /// <param name="covered">Something is being asked over it, and the keys are that window's.</param>
        public void Update(bool covered)
        {
            if (!IsOpen)
                return;

            if (!Mathf.Approximately(placedFor, SlotWindowLook.Inner(window)))
                Arrange();

            Settings();

            if (field.Focused)
                typedAt = Time.frameCount;

            var keyboard = Keyboard.current;
            if (covered || keyboard == null || Time.frameCount == openedAt)
                return;

            // Tab and Enter, also while the amount has the keys.
            if (keyRing.Update(Stops))
                return;

            // The press that ends an edit is not one more: by now the field has already let go of the keyboard.
            if (Time.frameCount - typedAt <= 1)
                return;

            if (keyboard.escapeKey.wasPressedThisFrame)
                Close();
            else if (SlotKeyRing.Live && keyRing.On == null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                Close();
        }

        // What Tab goes through, in the order it is read. What is hidden or greyed is passed over.
        private void Stops(List<Selectable> into)
        {
            into.Add(half);
            into.Add(field.Input);
            into.Add(twice);
            into.Add(min);
            into.Add(max);
            foreach (var level in levels)
                into.Add(level.Button);
            foreach (var step in steps)
            {
                into.Add(step.Less);
                into.Add(step.More);
            }

            into.Add(ok);
        }

        // ------------------------------------------------------------------ arranging

        private void Arrange()
        {
            Supply();
            SlotClassic.WindowType(window, Popover.Enabled);
            SlotWindowLook.Fit(window, Place(SlotWindowLook.Inner(window)));

            float inner = SlotWindowLook.Inner(window);
            if (!Mathf.Approximately(placedFor, inner))
                Place(inner);
        }

        private float Place(float inner)
        {
            placedFor = inner;
            float control = SlotWindowLook.ButtonHeight;
            float row = Popover.Enabled ? 42f : SlotWindowLook.ControlHeight;
            float y = 0f;

            bool quick = QuickPick;
            foreach (var controlButton in new[] { half, twice, min, max, ok })
            {
                UiSlotParts.PressWave(controlButton, !Popover.Enabled);
                SlotWindowLook.Show(controlButton, !quick);
            }
            SlotWindowLook.Show(field.Well, !quick);
            if (!quick)
            {
                UiSlotParts.Place(half, 0f, y, HalfWidth, control);
                field.Place(HalfWidth + Gap, y, inner - (HalfWidth + Gap) * 2f, control);
                UiSlotParts.Place(twice, inner - HalfWidth, y, HalfWidth, control);
                y += control + Gap;

                float each = (inner - Gap) * 0.5f;
                UiSlotParts.Place(min, 0f, y, each, row);
                UiSlotParts.Place(max, each + Gap, y, each, row);
                y += row + SlotWindowLook.SectionGap;
            }

            bool any = bet.Levels.Count > 0;
            SlotWindowLook.Show(levelsCaption, any && !quick);
            if (any && !quick)
            {
                UiSlotParts.Place(levelsCaption, 0f, y, inner, CaptionHeight);
                y += CaptionHeight + SlotWindowLook.CaptionGap;
            }

            float wide = (inner - Gap * (Across - 1)) / Across;
            for (int i = 0; i < levels.Count; i++)
            {
                bool on = i < bet.Levels.Count;
                SlotWindowLook.Show(levels[i].Button, on);
                if (on)
                    UiSlotParts.Place(levels[i].Button, i % Across * (wide + Gap), y + i / Across * (row + Gap), wide, row);
            }

            if (any)
                y += Mathf.CeilToInt(bet.Levels.Count / (float)Across) * (row + Gap) - Gap + SlotWindowLook.SectionGap;

            if (quick)
                return y - SlotWindowLook.SectionGap;

            for (int i = 0; i < steps.Count; i++)
            {
                bool on = i < steppers.Count;
                SlotWindowLook.Show(steps[i].Holder, on);
                if (!on)
                    continue;

                var step = steps[i];
                UiSlotParts.PressWave(step.Less, !Popover.Enabled);
                UiSlotParts.PressWave(step.More, !Popover.Enabled);
                float value = inner * 0.24f;
                float right = inner - StepWidth;
                UiSlotParts.Place(step.Holder, 0f, y, inner, row);
                UiSlotParts.Place(step.More, right, 0f, StepWidth, row);
                UiSlotParts.Place(step.Well, right - Gap - value, 0f, value, row);
                UiSlotParts.Place(step.Less, right - Gap * 2f - value - StepWidth, 0f, StepWidth, row);
                UiSlotParts.Place(step.Caption, 0f, 0f, right - Gap * 2f - value - StepWidth - 8f, row);
                y += row + Gap;
            }

            if (steppers.Count > 0)
                y += SlotWindowLook.SectionGap - Gap;

            UiSlotParts.Place(ok, 0f, y, inner, control);
            return y + control;
        }

        // ------------------------------------------------------------------ writing

        public void Relabel()
        {
            if (window == null)
                return;

            minText.text = Translator.T("slot.min");
            maxText.text = Translator.T("slot.max");
            okText.text = Translator.T("slot.ok");
            levelsCaption.text = Translator.T("slot.bet_levels");
        }

        /// <summary>The stake changed, or what it may be.</summary>
        public void Refresh()
        {
            if (window == null)
                return;

            if (levels.Count < bet.Levels.Count)
                Arrange();

            if (!field.Focused)
                field.Show();

            for (int i = 0; i < levels.Count && i < bet.Levels.Count; i++)
            {
                levels[i].Text.text = QuickPick ? SlotClassic.Figure(bet.Format(bet.Levels[i])) : SlotBet.Short(bet.Levels[i]);
                levels[i].Paint(bet.Levels[i] == bet.Amount, Popover.Enabled);
            }

            SlotWindowLook.Enable(half, bet.CanLower);
            SlotWindowLook.Enable(twice, bet.CanRaise);
            SlotWindowLook.Enable(min, bet.CanLower);
            Settings();
        }

        // Asked for rather than told: a game's setting changes when the game says so.
        private void Settings()
        {
            if (steps.Count < steppers.Count)
                Arrange();

            for (int i = 0; i < steps.Count && i < steppers.Count; i++)
            {
                var stepper = steppers[i];
                steps[i].Caption.text = Translator.Label(stepper.Label ?? string.Empty);
                string value = stepper.Value != null ? stepper.Value() : string.Empty;
                if (steps[i].Value.text != value)
                    steps[i].Value.text = value;
                SlotWindowLook.Enable(steps[i].Less, stepper.CanLess == null || stepper.CanLess());
                SlotWindowLook.Enable(steps[i].More, stepper.CanMore == null || stepper.CanMore());
            }
        }
    }
}
