using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // The blocks along the bottom of a slot layout: the balance, the last win, the bet, Play, Auto, and the free spins' badge.
    // Each builds its parts under a rect it is given, places them in page pixels for the size it is given, and paints them from
    // the skin. Where a block goes and how far it is drawn up is the layout's.

    internal static class SlotMetrics
    {
        public const float CaptionSize = 11f;
        public const float CaptionHeight = 15f;
    }

    // Balance, over:  o 1000.00 USD
    internal class SlotBalanceBlock
    {
        private const float CoinSize = 17f;
        private const float AmountSize = 16f;
        private const float CodeSize = 11f;
        private const float LineHeight = 21f;

        private readonly SlotCoin coin = new SlotCoin();
        public bool Stacked { get; set; }
        /// <summary>The font size of a Classic amount, which its layout works out for all three together.</summary>
        public float Figure { get; set; } = SlotClassic.WideFigure;
        public float Span => SlotClassic.Span(amount, amount.text);
        private TextMeshProUGUI caption;
        private TextMeshProUGUI amount;
        private TextMeshProUGUI code;
        private UiSlotSkin skin;
        private Vector2 size;

        public void Build(RectTransform root)
        {
            caption = UiSlotParts.Label(root, "Caption", SlotMetrics.CaptionSize, TextAlignmentOptions.Left, true);
            coin.Build(root);
            amount = UiSlotParts.Label(root, "Amount", AmountSize, TextAlignmentOptions.Left, true);
            code = UiSlotParts.Label(root, "Code", CodeSize, TextAlignmentOptions.Left, true);
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            Arrange();
        }

        public void Paint(UiSlotSkin dressed)
        {
            if (skin != null && skin.Classic && !dressed.Classic)
                SlotClassic.Restore(caption, amount, code, AmountSize, TextAlignmentOptions.Left);
            skin = dressed;
            UiSlotParts.Ink(caption, skin, skin.Caption);
            UiSlotParts.Ink(amount, skin, skin.Balance);
            UiSlotParts.Ink(code, skin, skin.Currency);
            Relabel();
            Arrange();
        }

        public void Relabel() => caption.text = Translator.T("slot.balance");

        public void Show(string value, string currency, string picture)
        {
            amount.text = value ?? string.Empty;
            code.text = (currency ?? string.Empty).ToUpperInvariant();

            if (skin != null && !skin.Classic)
                coin.Show(skin, currency, picture);
            else
                coin.Rect.gameObject.SetActive(false);
            Arrange();
        }

        // The code stands just after the number however long it is, rather than at the far end of the room there is.
        private void Arrange()
        {
            if (size.x <= 0f || skin == null)
                return;

            if (skin.Classic)
            {
                SlotClassic.Amount(caption, amount, code, size.x, size.y, Figure,
                    Stacked ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
                return;
            }

            float y = (size.y - SlotMetrics.CaptionHeight - LineHeight) * 0.5f;
            UiSlotParts.Place(caption, 0f, y, size.x, SlotMetrics.CaptionHeight);

            y += SlotMetrics.CaptionHeight;
            coin.Place(0f, y + (LineHeight - CoinSize) * 0.5f, CoinSize);

            float x = CoinSize + 6f;
            float codeWidth = code.text.Length > 0 ? UiSlotParts.Wide(code, CodeSize) + 2f : 0f;
            float wide = Mathf.Min(size.x - x - codeWidth - 5f, UiSlotParts.Wide(amount, AmountSize) + 2f);
            UiSlotParts.Place(amount, x, y, wide, LineHeight);
            UiSlotParts.Place(code, x + wide + 5f, y + 1f, codeWidth, LineHeight);
        }
    }

    // What the last round won, in the room between the balance and the bet. Nothing while it won nothing.
    internal class SlotWinBlock
    {
        public bool Stacked { get; set; }
        /// <summary>The font size of a Classic amount, which its layout works out for all three together.</summary>
        public float Figure { get; set; } = SlotClassic.WideFigure;
        public float Span => SlotClassic.Span(value, total);
        private const float ValueSize = 22f;
        private const float OneLine = 34f;

        // What was won, which the value is still counting up to for a moment.
        private string total;
        private TextMeshProUGUI caption;
        private TextMeshProUGUI value;
        private UiSlotSkin skin;
        private Vector2 size;

        public void Build(RectTransform root)
        {
            caption = UiSlotParts.Label(root, "Caption", SlotMetrics.CaptionSize, TextAlignmentOptions.Center, true);
            value = UiSlotParts.Label(root, "Value", ValueSize, TextAlignmentOptions.Center, true);
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            Arrange();
        }

        private void Arrange()
        {
            if (size.x <= 0f)
                return;

            if (skin != null && skin.Classic)
            {
                caption.gameObject.SetActive(true);
                SlotClassic.Amount(caption, value, null, size.x, size.y, Figure,
                    Stacked ? TextAlignmentOptions.Right : TextAlignmentOptions.Center);
                return;
            }
            bool any = !string.IsNullOrEmpty(value.text);
            bool two = size.y > OneLine;
            if (caption.gameObject.activeSelf != (any && two))
                caption.gameObject.SetActive(any && two);

            float top = two ? (size.y - SlotMetrics.CaptionHeight - 27f) * 0.5f : 0f;
            UiSlotParts.Place(caption, 0f, top, size.x, SlotMetrics.CaptionHeight);
            UiSlotParts.Place(value, 0f, two ? top + SlotMetrics.CaptionHeight : 0f, size.x, two ? 27f : size.y);
        }

        public void Paint(UiSlotSkin dressed)
        {
            if (skin != null && skin.Classic && !dressed.Classic)
                SlotClassic.Restore(caption, value, null, ValueSize, TextAlignmentOptions.Center);
            skin = dressed;
            UiSlotParts.Ink(caption, skin, skin.Caption);
            UiSlotParts.Ink(value, skin, skin.Win);
            Relabel();
            Arrange();
        }

        public void Relabel() => caption.text = Translator.T("slot.win");

        public void Count(string text) => value.text = text;

        public void Show(string text)
        {
            total = text;
            if (value.text == text)
                return;

            value.text = text;
            Arrange();
        }
    }

    //  Bet        |  ^      what opens the bet window, and the levels above and below
    //  2.00 USD   |  v
    //
    // The box it is in is the layout's: in the one with Play and Auto, or by itself on an upright phone.
    internal class SlotBetBlock
    {
        public const float KeyWidth = 44f;
        private const float Pad = 14f;
        private const float AmountSize = 17f;
        private const float CodeSize = 11f;

        private TextMeshProUGUI caption;
        private TextMeshProUGUI amount;
        private TextMeshProUGUI code;
        private RoundedBox line;
        private UiSlotSkin skin;
        private SlotBet bet;
        private string free;
        private Vector2 size;

        public Button Down { get; private set; }

        public Button Up { get; private set; }

        public Button Open { get; private set; }

        /// <summary>The font size of a Classic amount, which its layout works out for all three together.</summary>
        public float Figure { get; set; } = SlotClassic.WideFigure;
        public float Span => SlotClassic.Span(amount, amount.text);

        /// <summary>The room for the Classic stake over Play on an upright phone.</summary>
        public float Middle { get; set; }

        public void Build(RectTransform root, SlotBet rules, UnityEngine.Events.UnityAction opened)
        {
            bet = rules;
            Open = UiSlotParts.Button(root, "Stake");
            caption = UiSlotParts.Label(Open.transform, "Caption", SlotMetrics.CaptionSize, TextAlignmentOptions.Left, true);
            amount = UiSlotParts.Label(Open.transform, "Value", AmountSize, TextAlignmentOptions.Left, true);
            code = UiSlotParts.Label(Open.transform, "Code", CodeSize, TextAlignmentOptions.Left, true);
            line = UiWindowParts.Box(root, "Line");
            line.raycastTarget = false;
            Down = UiSlotParts.Button(root, "Level Down");
            Up = UiSlotParts.Button(root, "Level Up");

            UiSlotParts.On(Open, opened);
            UiSlotParts.On(Down, () => bet.StepLevel(-1));
            UiSlotParts.On(Up, () => bet.StepLevel(1));
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            if (skin != null && skin.Classic)
            {
                // In portrait the two keys flank Play, one line below the amount.
                bool stacked = height > 80f;
                float side = stacked ? 44f : 40f;
                float y = stacked ? height - 56f : (height - side) * .5f;
                float wide = stacked ? Middle : width - side * 2f - 8f;
                UiSlotParts.Place(Open, (width - wide) * .5f, 0f, wide, stacked ? 42f : height);
                UiSlotParts.Place(Down, stacked ? width * .30f - side * .5f : 0f, y, side, side);
                UiSlotParts.Place(Up, stacked ? width * .70f - side * .5f : width - side, y, side, side);
                SlotClassic.Step(Down, false, side);
                SlotClassic.Step(Up, true, side);
                Arrange();
                return;
            }
            float stake = width - KeyWidth;
            UiSlotParts.Place(Open, 0f, 0f, stake, height);
            UiSlotParts.Place(line, stake, 8f, 1f, height - 16f);

            UiSlotParts.Place(Up, stake + 2f, 1f, KeyWidth - 3f, height * 0.5f - 1f);
            UiSlotParts.Place(Down, stake + 2f, height * 0.5f, KeyWidth - 3f, height * 0.5f - 1f);
            Arrange();
        }

        private void Arrange()
        {
            if (size.x <= 0f)
                return;

            if (skin != null && skin.Classic)
            {
                var stakeSize = ((RectTransform)Open.transform).sizeDelta;
                SlotClassic.Amount(caption, amount, code, stakeSize.x, stakeSize.y, Figure, TextAlignmentOptions.Center);
                return;
            }
            float room = size.x - KeyWidth - Pad - 6f;
            float y = (size.y - SlotMetrics.CaptionHeight - 22f) * 0.5f;
            UiSlotParts.Place(caption, Pad, y, room, SlotMetrics.CaptionHeight);

            float codeWidth = code.text.Length > 0 ? UiSlotParts.Wide(code, CodeSize) + 2f : 0f;
            float wide = Mathf.Min(room - codeWidth - 4f, UiSlotParts.Wide(amount, AmountSize) + 2f);
            y += SlotMetrics.CaptionHeight;
            UiSlotParts.Place(amount, Pad, y, wide, 22f);
            UiSlotParts.Place(code, Pad + wide + 4f, y + 1f, codeWidth, 22f);
        }

        public void Paint(UiSlotSkin dressed)
        {
            if (skin != null && skin.Classic && !dressed.Classic)
                SlotClassic.Restore(caption, amount, code, AmountSize, TextAlignmentOptions.Left);
            skin = dressed;
            var ink = skin.Panel.Ink;
            line.gameObject.SetActive(!skin.Classic);
            var bare = UiSlotParts.Bare(ink, 10f);
            UiSlotParts.Dress(Open, bare, skin);
            UiSlotParts.Dress(Down, bare, skin);
            UiSlotParts.Dress(Up, bare, skin);
            // A repaint can happen after layout for this frame. Keep the Classic
            // keys visible until their next placement instead of flashing arrows.
            if (!skin.Classic)
            {
                SlotClassicIcon.Hide(Down);
                SlotClassicIcon.Hide(Up);
                UiSlotParts.Glyph(Down.transform, ESlotGlyph.Down, 15f, ink, skin.Lower);
                UiSlotParts.Glyph(Up.transform, ESlotGlyph.Up, 15f, ink, skin.Raise);
            }
            UiSlotParts.Pill(line, new Color(ink.r, ink.g, ink.b, 0.16f), 0f);
            UiSlotParts.Ink(caption, skin, skin.Caption);
            UiSlotParts.Ink(amount, skin, ink);
            UiSlotParts.Ink(code, skin, skin.Currency);
            Relabel();
            Refresh();
        }

        public void Relabel() => caption.text = Translator.T("bet_info.bet");

        public void ShowCoin(string currency)
        {
            code.text = (currency ?? string.Empty).ToUpperInvariant();
            Arrange();
        }

        /// <summary>What a free spin is played at, in the place of the stake; null for the stake.</summary>
        public void ShowFree(string value)
        {
            if (free == value)
                return;

            free = value;
            Refresh();
        }

        public void Refresh()
        {
            string value = free ?? (bet.Count > 1 ? bet.TotalText : bet.Text);
            amount.text = skin != null && skin.Classic ? SlotClassic.Figure(value) : value;
            Arrange();
        }

        public void Enable(bool open)
        {
            open &= bet.Ready;
            UiSlotParts.Enable(Open, open, skin);
            UiSlotParts.Enable(Down, open && bet.NextLevel(-1) >= 0, skin);
            UiSlotParts.Enable(Up, open && bet.NextLevel(1) >= 0, skin);
        }
    }

    // Play: round, and the biggest thing on the page. While auto is running it is what stops it.
    internal class SlotPlayBlock
    {
        private bool busy;
        private TextMeshProUGUI caption;
        private UiSlotSkin skin;
        private Vector2 size;
        private float span = 40f;
        private string said = string.Empty;
        private bool free;
        private bool running;

        public Button Button { get; private set; }

        public void Build(RectTransform root, UnityEngine.Events.UnityAction pressed)
        {
            Button = UiSlotParts.Button(root, "Play");
            caption = UiSlotParts.Label(Button.transform, "Caption", 13f, TextAlignmentOptions.Center, true);
            UiSlotParts.On(Button, pressed);
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            UiSlotParts.Place(Button, 0f, 0f, width, height);
            span = Mathf.Min(width, height) * 0.42f;
            UiWindowParts.Pin(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(width * 0.66f, 16f), new Vector2(0f, height * 0.13f));

            if (skin != null)
                Paint(skin);
        }

        private SlotFace Face => running ? skin.Stop : free ? skin.FreeSpin : skin.Play;

        public void Paint(UiSlotSkin dressed)
        {
            skin = dressed;
            UiSlotParts.Dress(Button, Face, skin);
            UiSlotParts.Round(Button, size);
            UiSlotParts.Ink(caption, skin, Face.Ink);
            Glyph();
        }

        public void Show(bool isFree, bool isRunning, bool isBusy = false)
        {
            if (free == isFree && running == isRunning && busy == isBusy)
                return;

            free = isFree;
            running = isRunning;
            busy = isBusy;
            if (skin != null)
                Paint(skin);
        }

        // Move the symbol up to leave room for a caption. The plate stays centered.
        private void Glyph()
        {
            if (skin.Classic)
            {
                // The plate and the symbol share a single graphic, including the shadow beyond the rim.
                UiSlotParts.Pill(Button.GetComponent<RoundedBox>(), Face.Fill, size.x * .5f);
                var symbol = running ? SlotClassicIcon.Kind.Stop :
                    busy || free ? SlotClassicIcon.Kind.Play : SlotClassicIcon.Kind.Spin;
                SlotClassicIcon.Draw(Button, symbol, size.x * .543f, Face.Ink,
                    said.Length > 0 ? span * .22f : 0f);
            }
            else
            {
                SlotClassicIcon.Hide(Button);
                if (running)
                    UiSlotParts.Glyph(Button.transform, ESlotGlyph.Stop, span * 0.86f, Face.Ink, skin.StopIcon);
                else
                    UiSlotParts.Glyph(Button.transform, ESlotGlyph.Play, span, Face.Ink, skin.PlayIcon);
            }

            bool captioned = said.Length > 0;
            caption.gameObject.SetActive(captioned);

            var up = new Vector2(0f, captioned ? span * 0.2f : 0f);
            foreach (var name in new[] { "Glyph", "Picture" })
            {
                var icon = Button.transform.Find(name) as RectTransform;
                if (icon != null)
                    icon.anchoredPosition = up;
            }
        }

        public void Say(string text)
        {
            text = text ?? string.Empty;
            if (said == text && caption.text == text)
                return;

            said = text;
            caption.text = text;
            if (skin != null)
                Glyph();
        }
    }

    internal class SlotAutoBlock
    {
        private TextMeshProUGUI text;
        private RoundedBox pill;
        private TextMeshProUGUI count;
        private int left = -1;
        private UiSlotSkin skin;
        private Vector2 size;
        private bool running;

        public Button Button { get; private set; }

        public void Build(RectTransform root, UnityEngine.Events.UnityAction pressed)
        {
            Button = UiSlotParts.Button(root, "Auto");
            pill = UiWindowParts.Find<RoundedBox>(Button.transform, "Spins Left");
            if (pill != null)
                pill.gameObject.SetActive(false);
            text = UiSlotParts.Label(Button.transform, "Label", 14f, TextAlignmentOptions.Center, true);
            UiWindowParts.Stretch(text.rectTransform, 6f, 2f, 6f, 2f);
            UiSlotParts.On(Button, pressed);
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            UiSlotParts.Place(Button, 0f, 0f, width, height);
            if (skin != null)
                Paint(skin);
        }

        public void Paint(UiSlotSkin dressed)
        {
            skin = dressed;
            // Lettering on the group it is in, until it is running.
            bool counted = skin.Classic && running && left >= 0;
            text.gameObject.SetActive(!counted);
            if (counted)
                ShowCount();
            else if (pill != null)
                pill.gameObject.SetActive(false);

            var face = running ? skin.AutoOn : UiSlotParts.Bare(skin.Panel.Ink, 10f);
            UiSlotParts.Dress(Button, face, skin);
            UiSlotParts.Round(Button, size);
            UiSlotParts.Ink(text, skin, face.Ink);
            if (skin.Classic)
            {
                SlotClassicIcon.Draw(Button, SlotClassicIcon.Kind.Auto, size.x * .65f, face.Ink, counted ? 10f : 8f);
                UiSlotParts.Place(text, 0f, size.y - 16f, size.x, 15f);
                text.fontStyle |= FontStyles.UpperCase;
                text.characterSpacing = 6f;
                text.fontSizeMax = 11f;
            }
            else
            {
                SlotClassicIcon.Hide(Button);
                text.fontStyle &= ~FontStyles.UpperCase;
                text.characterSpacing = 0f;
                UiWindowParts.Stretch(text.rectTransform, 6f, 2f, 6f, 2f);
                text.fontSizeMax = 14f;
            }
            Relabel();
        }

        public void Relabel() => text.text = Translator.T("slot.auto");

        // Use the label's space so the stop square and the button hit areas stay put.
        private void ShowCount()
        {
            if (count == null)
            {
                pill = UiWindowParts.Box(Button.transform, "Spins Left");
                pill.raycastTarget = false;
                count = UiSlotParts.Label(pill.transform, "Count", 13f, TextAlignmentOptions.Center, true);
                count.fontSizeMin = 5f;
                UiWindowParts.Stretch(count.rectTransform, 3f, 0f, 3f, 0f);
            }

            pill.gameObject.SetActive(true);
            const float width = 42f, height = 19f;
            UiSlotParts.Place(pill, (size.x - width) * .5f, size.y - height, width, height);
            UiSlotParts.Pill(pill, skin.Play.Fill, height * .5f);
            pill.SetBorderSize(1.5f);
            pill.SetBorderColor(UiSlotSkin.Accent);
            UiSlotParts.Ink(count, skin, UiSlotSkin.Accent);
            count.text = left.ToString(CultureInfo.InvariantCulture);
        }

        public void Show(bool isRunning, int remaining)
        {
            if (running == isRunning && left == remaining)
                return;

            bool digitsOnly = running && isRunning && left >= 0 && remaining >= 0;
            left = remaining;
            if (digitsOnly && count != null)
            {
                count.text = left.ToString(CultureInfo.InvariantCulture);
                return;
            }

            running = isRunning;
            if (skin != null)
                Paint(skin);
        }
    }

    // How many free spins the player has, on the edge of Play. Only while there are some, and pressed it asks about them again:
    // that is the whole of switching between playing them and betting.
    internal class SlotFreeBadge
    {
        private TextMeshProUGUI text;
        private UiSlotSkin skin;
        private Vector2 size;
        private int count;

        public Button Button { get; private set; }

        public void Build(RectTransform root, UnityEngine.Events.UnityAction pressed)
        {
            Button = UiSlotParts.Button(root, "Free Spins");
            text = UiSlotParts.Label(Button.transform, "Label", 14f, TextAlignmentOptions.Center, true);
            UiWindowParts.Stretch(text.rectTransform, 3f, 1f, 3f, 1f);
            UiSlotParts.On(Button, pressed);
            Button.gameObject.SetActive(count > 0);
        }

        public void Place(float width, float height)
        {
            size = new Vector2(width, height);
            UiSlotParts.Place(Button, 0f, 0f, width, height);
            if (skin != null)
                Paint(skin);
        }

        public void Paint(UiSlotSkin dressed)
        {
            skin = dressed;
            UiSlotParts.Dress(Button, skin.FreeSpin, skin);
            UiSlotParts.Round(Button, size);
            UiSlotParts.Ink(text, skin, skin.FreeSpin.Ink);

            if (skin.FreeSpin.Sprite == null)
                Button.GetComponent<RoundedBox>().SetBorderSize(Mathf.Min(2f, skin.FreeSpin.BorderSize));
        }

        public void Show(int left)
        {
            count = left;
            text.text = left.ToString(CultureInfo.InvariantCulture);
            if (Button.gameObject.activeSelf != left > 0)
                Button.gameObject.SetActive(left > 0);
        }
    }
}
