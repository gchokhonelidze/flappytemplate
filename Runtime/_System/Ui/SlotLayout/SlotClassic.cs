using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    internal static class SlotClassic
    {
        private const float ValueSize = 23f;
        private const float CaptionSize = 12f;

        // Group the display only. Bet.Text and the strings sent to the server stay untouched.
        public static string Figure(string text)
        {
            if (string.IsNullOrEmpty(text) || !decimal.TryParse(text, NumberStyles.Number,
                CultureInfo.InvariantCulture, out var value))
                return text;
            int point = text.IndexOf('.');
            int digits = point < 0 ? 0 : text.Length - point - 1;
            return value.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        public static void Pointer(RectTransform parent, float x, float scale)
        {
            var tip = UiWindowParts.Box(parent, "Popover Tip");
            tip.gameObject.SetActive(true);
            tip.raycastTarget = false;
            UiSlotParts.Need<LayoutElement>(tip.gameObject).ignoreLayout = true;
            UiSlotParts.Pill(tip, UiSlotSkin.Popover, 1f);
            var rect = tip.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = Vector2.one * (13f * scale);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        public static void Fade(RoundedBox box)
        {
            // Older scenes can carry a second divider as a prefab override.
            var oldRule = UiWindowParts.Find<RoundedBox>(box.transform.parent, "Divider Right");
            if (oldRule != null && oldRule.gameObject.activeSelf)
                oldRule.gameObject.SetActive(false);

            // Same four stops as the Classic preview, from the bottom edge upward.
            UiSlotParts.Pill(box, new Color32(6, 6, 9, 255), 0f);
            // RoundedBox softens the solid fill outside the gradient, leaving a line at its transparent end.
            box.EdgeSoftness = 0f;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.644f, 0f), new GradientAlphaKey(.56f, .54f),
                    new GradientAlphaKey(.476f, .63f), new GradientAlphaKey(0f, 1f) });
            box.FillGradient = gradient;
            box.FillGradientAngle = 90f;
            box.FillGradientMode = EFillGradient.Linear;
        }

        public static float Measure(TextMeshProUGUI label) =>
            UiSlotParts.Wide(label, ValueSize) + 10f;

        public static void Center(UiWindow window)
        {
            window.Center();
            window.Draggable = false;
            window.ShowScrollbar = false;
            window.Panel.SetCornerRadius(24f);
            window.Caption.SetBorderSize(0f);
            var accent = UiSlotSkin.Silver;
            if (window.TryGetComponent<SoundWindow>(out var sound))
            {
                var style = sound.Style;
                style.SwitchOnFill = style.FillColor = accent;
                style.FillOffColor = new Color(accent.r, accent.g, accent.b, .25f);
                sound.Style = style;
            }
            if (window.TryGetComponent<StatisticsWindow>(out var statistics))
            {
                var style = statistics.Style;
                style.TabActiveText = style.CountColor = style.PositiveColor = accent;
                statistics.Style = style;
            }
            if (window.TryGetComponent<HotkeysWindow>(out var hotkeys))
            {
                var style = hotkeys.Style;
                style.KeyBoundFill = style.KeyDownFill = style.CapFill = style.CapDownFill = style.ButtonOnFill = accent;
                style.CapDisabledFill = new Color(accent.r, accent.g, accent.b, .3f);
                hotkeys.Style = style;
            }
        }

        // A runtime skin swap reuses the labels, including their TMP sizing properties.
        public static void Restore(TextMeshProUGUI caption, TextMeshProUGUI value, TextMeshProUGUI code,
            float valueSize, TextAlignmentOptions alignment)
        {
            caption.fontStyle = FontStyles.Bold;
            caption.alignment = value.alignment = alignment;
            caption.fontSizeMax = 11f;
            value.fontSizeMax = valueSize;
            value.fontSizeMin = Mathf.Max(6f, valueSize * .38f);
            value.characterWidthAdjustment = 0f;
            if (code != null)
            {
                code.alignment = TextAlignmentOptions.Left;
                code.fontSizeMax = 11f;
            }
        }

        // Put the currency on the caption line. A long amount gets the full width of its column.
        public static void Amount(TextMeshProUGUI caption, TextMeshProUGUI value, TextMeshProUGUI code,
            float width, float height, TextAlignmentOptions align)
        {
            float line = Mathf.Min(27f, height * .64f);
            float cap = Mathf.Min(16f, height - line);
            float y = (height - line - cap) * .5f;
            caption.fontStyle |= FontStyles.UpperCase;
            float suffix = code != null && !string.IsNullOrEmpty(code.text)
                ? Mathf.Min(width * .36f, UiSlotParts.Wide(code, 10f) + 5f) : 0f;
            float title = Mathf.Min(width - suffix, UiSlotParts.Wide(caption, CaptionSize) + 3f);
            float x = align == TextAlignmentOptions.Left ? 0f :
                align == TextAlignmentOptions.Right ? width - title - suffix : (width - title - suffix) * .5f;
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontSizeMax = CaptionSize;
            caption.fontSizeMin = 6f;
            UiSlotParts.Place(caption, x, y, title, cap);
            if (code != null)
            {
                code.alignment = TextAlignmentOptions.Right;
                code.fontSizeMax = 10f;
                UiSlotParts.Place(code, x + title, y, suffix, cap);
            }
            value.alignment = align;
            value.fontSizeMax = ValueSize;
            value.fontSizeMin = 6f;
            value.characterWidthAdjustment = 18f;
            UiSlotParts.Place(value, 0f, y + cap, width, line);
        }

        public static void Step(Button button, bool more, float side)
        {
            var box = button.GetComponent<RoundedBox>();
            UiSlotParts.Pill(box, Color.clear, side * .5f);
            SlotClassicIcon.Draw(button, more ? SlotClassicIcon.Kind.More : SlotClassicIcon.Kind.Less,
                side * .86f, Color.white);
        }
    }
}
