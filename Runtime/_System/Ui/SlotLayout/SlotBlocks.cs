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

            if (skin != null)
                coin.Show(skin, currency, picture);
            Arrange();
        }

        // The code stands just after the number however long it is, rather than at the far end of the room there is.
        private void Arrange()
        {
            if (size.x <= 0f || skin == null)
                return;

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
        private const float ValueSize = 22f;
        private const float OneLine = 34f;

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
            skin = dressed;
            UiSlotParts.Ink(caption, skin, skin.Caption);
            UiSlotParts.Ink(value, skin, skin.Win);
            Relabel();
            Arrange();
        }

        public void Relabel() => caption.text = Translator.T("slot.win");

        public void Show(string text)
        {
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
            skin = dressed;
            var ink = skin.Panel.Ink;
            var bare = UiSlotParts.Bare(ink, 10f);
            UiSlotParts.Dress(Open, bare, skin);
            UiSlotParts.Dress(Down, bare, skin);
            UiSlotParts.Dress(Up, bare, skin);
            UiSlotParts.Glyph(Down.transform, ESlotGlyph.Down, 15f, ink, skin.Lower);
            UiSlotParts.Glyph(Up.transform, ESlotGlyph.Up, 15f, ink, skin.Raise);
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
            amount.text = free ?? (bet.Count > 1 ? bet.TotalText : bet.Text);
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

        public void Show(bool isFree, bool isRunning)
        {
            if (free == isFree && running == isRunning)
                return;

            free = isFree;
            running = isRunning;
            if (skin != null)
                Paint(skin);
        }

        // A triangle rather than a word, which says play in every language. It moves up for a caption under it.
        private void Glyph()
        {
            if (running)
                UiSlotParts.Glyph(Button.transform, ESlotGlyph.Stop, span * 0.86f, Face.Ink, skin.StopIcon);
            else
                UiSlotParts.Glyph(Button.transform, ESlotGlyph.Play, span, Face.Ink, skin.PlayIcon);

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
        private UiSlotSkin skin;
        private Vector2 size;
        private bool running;

        public Button Button { get; private set; }

        public void Build(RectTransform root, UnityEngine.Events.UnityAction pressed)
        {
            Button = UiSlotParts.Button(root, "Auto");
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
            var face = running ? skin.AutoOn : UiSlotParts.Bare(skin.Panel.Ink, 10f);
            UiSlotParts.Dress(Button, face, skin);
            UiSlotParts.Round(Button, size);
            UiSlotParts.Ink(text, skin, face.Ink);
            Relabel();
        }

        public void Relabel() => text.text = Translator.T("slot.auto");

        public void Show(bool isRunning)
        {
            if (running == isRunning)
                return;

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
