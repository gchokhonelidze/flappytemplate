using System.Globalization;
using TMPro;
using UnityEngine;

namespace FlappyTemplate
{
    // The outcome chip a slot layout comes with, in the skin's chip - its winning one when the bet paid its stake back or more.
    // What it says is the layout's OutcomeOf, which is what the bet's own sheet says as well: what the bet paid as a multiple
    // of its stake, unless the game has said how its outcomes are written.
    [AddComponentMenu("UI/Ui Slot Chip")]
    public class UiSlotChip : UiHistoryElement
    {
        private const float Width = 50f;
        private const float Height = 24f;
        private const float TextSize = 13f;

        [SerializeField]
        private RoundedBox box;

        [SerializeField]
        private TextMeshProUGUI label;

        private bool paid;

        /// <summary>The template a strip copies its chips from, switched off. Found if it is already there.</summary>
        internal static UiSlotChip Template(Transform parent)
        {
            var found = UiWindowParts.Find<UiSlotChip>(parent, "Chip");
            if (found != null)
            {
                // Saved with the page, at the size a chip was then.
                found.Size();
                return found;
            }

            var made = UiWindowParts.Box(parent, "Chip");
            made.gameObject.SetActive(false);
            made.rectTransform.sizeDelta = new Vector2(Width, Height);
            made.raycastTarget = true;

            var text = UiSlotParts.Label(made.transform, "Value", TextSize, TextAlignmentOptions.Center, true);
            UiWindowParts.Stretch(text.rectTransform, 5f, 2f, 5f, 2f);

            var chip = made.gameObject.AddComponent<UiSlotChip>();
            chip.box = made;
            chip.label = text;
            chip.Plate = made;
            return chip;
        }

        private void Size()
        {
            var size = new Vector2(Width, Height);
            if (Rect.sizeDelta != size)
                Rect.sizeDelta = size;

            if (label != null && !Mathf.Approximately(label.fontSizeMax, TextSize))
            {
                label.fontSizeMax = TextSize;
                label.fontSizeMin = Mathf.Max(6f, TextSize * 0.5f);
            }
        }

        public override void Write(HistoryDto value)
        {
            base.Write(value);
            if (value == null)
                return;

            var layout = GetComponentInParent<UiSlotLayout>(true);
            paid = Payout(value) >= 1m;
            label.text = layout != null ? layout.OutcomeOf(value) : Text(value);
            Paint();
        }

        /// <summary>What a bet paid, as a multiple of its stake.</summary>
        public static decimal Payout(HistoryDto bet)
        {
            decimal stake = bet != null ? SlotBet.Parse(bet.BetAmount) : 0m;
            return stake > 0m ? SlotBet.Parse(bet.WinAmount) / stake : 0m;
        }

        /// <summary>The same as it is written: 0x, 1.99x, 25x, 1.5Kx.</summary>
        public static string Text(HistoryDto bet) => Text(Payout(bet)) + "x";

        /// <summary>Puts the skin of the layout it is in on it.</summary>
        public void Paint()
        {
            var layout = GetComponentInParent<UiSlotLayout>(true);
            var skin = layout != null ? layout.Skin : UiSlotSkin.Default;
            var face = paid ? skin.ChipWin : skin.Chip;

            UiSlotParts.Dress(box, face);
            UiSlotParts.Ink(label, skin, face.Ink);
        }

        // Cut rather than rounded: 1.999 did not pay 2.
        private static string Text(decimal payout)
        {
            if (payout >= 1000m)
                return SlotBet.Short(decimal.Truncate(payout));

            decimal scale = payout >= 100m ? 1m : payout >= 10m ? 10m : 100m;
            return (decimal.Truncate(payout * scale) / scale).ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
