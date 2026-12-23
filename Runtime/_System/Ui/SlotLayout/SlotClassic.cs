using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    internal static class SlotClassic
    {
        /// <summary>The largest an amount is written, on a wide screen and on an upright phone.</summary>
        public const float WideFigure = 19f, PhoneFigure = 17f;
        private const float CaptionSize = 12f;
        private static TMP_FontAsset body;

        public static TMP_FontAsset Body
        {
            get
            {
                if (body == null)
                    body = Resources.Load<TMP_FontAsset>("SlotClassic/DMSans-SemiBold");
                return body;
            }
        }

        // CSS ease-out (0,0,.58,1), measured in page pixels, independent of the canvas scale.
        private static float EaseOut(float time, float duration, float overshoot, float period)
        {
            float x = Mathf.Clamp01(time / duration);
            if (x == 0f || x == 1f) return x;
            float t = Mathf.Sqrt(x);
            for (int i = 0; i < 4; i++)
                t -= (t * t * (1.74f - .74f * t) - x) / (t * (3.48f - 2.22f * t));
            return t * t * (3f - 2f * t);
        }

        private static Tween Rise(RectTransform rect, CanvasGroup group, float duration)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas : null;
            float scale = root != null ? root.scaleFactor * Mathf.Abs(rect.parent.lossyScale.y / root.transform.lossyScale.y) : 1f;
            float travel = 12f * UiWindowScreen.PixelRatio / Mathf.Max(.01f, scale);
            Vector2 rest = rect.anchoredPosition;
            Vector2 last = rest;
            void Frame(float t)
            {
                if (rect.anchoredPosition != last)
                    rest = rect.anchoredPosition;
                last = rest + Vector2.down * (travel * (1f - t));
                rect.anchoredPosition = last;
                group.alpha = t;
            }
            Frame(0f);
            return DOTween.To(() => 0f, Frame, 1f, duration).SetEase(EaseOut)
                .OnKill(() => { if (rect != null && group != null) Frame(1f); });
        }

        private static Tween Pop(RectTransform rect, CanvasGroup group) => Rise(rect, group, .13f);
        private static Tween Modal(RectTransform rect, CanvasGroup group) => Rise(rect, group, .18f);

        public static void Menu(RectTransform zone, bool classic)
        {
            DOTween.Kill(zone);
            foreach (var button in zone.GetComponentsInChildren<Button>(true))
                SlotClassicButton.Set(button, classic, true);
            if (classic)
                Pop(zone, UiSlotParts.Need<CanvasGroup>(zone.gameObject)).SetUpdate(true).SetTarget(zone)
                    .SetLink(zone.gameObject, LinkBehaviour.KillOnDisable);
        }

        // Only replace the default face. A game's own fonts in custom dialog content stay intact.
        public static void WindowType(UiWindow window, bool classic, bool centered = false)
        {
            if (Application.isPlaying)
            {
                window.Entrance = !classic ? null : centered ? Modal : Pop;
                foreach (var button in window.GetComponentsInChildren<Button>(true))
                    SlotClassicButton.Set(button, classic);
            }
            var original = TMP_Settings.defaultFontAsset;
            var from = classic ? original : Body;
            var to = classic ? Body : original;
            foreach (var label in window.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.font == from)
                    label.font = to;
            }
        }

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

            // CSS blends this dark overlay in sRGB. Match the light transmitted by
            // the four stops on a linear canvas, sampling halfway up the long fade too.
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            GradientAlphaKey Stop(float opacity, float position) => new GradientAlphaKey(
                linear ? 1f - Mathf.GammaToLinearSpace(1f - opacity) : opacity, position);
            UiSlotParts.Pill(box, linear ? new Color32(14, 14, 18, 255) : new Color32(6, 6, 9, 255), 0f);
            // RoundedBox softens the solid fill outside the gradient, leaving a line at its transparent end.
            box.EdgeSoftness = 0f;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { Stop(.644f, 0f), Stop(.56f, .54f), Stop(.476f, .63f), Stop(.238f, .815f), Stop(0f, 1f) });
            box.FillGradient = gradient;
            box.FillGradientAngle = 90f;
            box.FillGradientMode = EFillGradient.Linear;
        }

        internal static readonly Color Surface = new Color32(32,33,38,255);
        internal static readonly Color Paper = new Color32(240,241,243,255);
        internal static readonly Color Muted = new Color32(175,177,186,255);
        internal static readonly Color Tile = new Color32(53,54,61,255);
        private static Texture2D symbols;

        internal static RawImage Symbol(Transform parent, string name, int slot, Color color,
            float x, float y, float side)
        {
            if (symbols == null) symbols = Resources.Load<Texture2D>("SlotClassic/ClassicMenu");
            var rect = UiWindowParts.Rect(parent, name);
            UiSlotParts.Need<CanvasRenderer>(rect.gameObject);
            var image = UiSlotParts.Need<RawImage>(rect.gameObject);
            image.raycastTarget = false;
            image.texture = symbols;
            image.uvRect = new Rect(slot % 4 * .25f, .75f - slot / 4 * .25f, .25f, .25f);
            image.color = color;
            UiSlotParts.Place(rect, x, y, side, side);
            return image;
        }

        internal static void Header(UiWindow window, bool floating)
        {
            float inset = floating ? 14f : 24f;
            float close = floating ? 28f : 34f;
            window.CaptionHeight = floating ? 46f : 76f;
            window.SetContentPadding(inset, 0f, inset, inset);
            UiSlotParts.Pill(window.Caption, Color.clear, 0f);
            var title = window.TitleText;
            UiWindowParts.Stretch(title.rectTransform, inset, 0f, close + inset + 8f, 0f);
            title.alignment = TextAlignmentOptions.Left;
            title.fontSizeMax = title.fontSize = floating ? 17f : 22f;
            title.color = Paper;
            title.font = Body;
            title.fontStyle = FontStyles.Bold;
            var key = window.CloseBox;
            UiWindowParts.Pin(key.rectTransform, Vector2.one, Vector2.one * close, new Vector2(-inset, -(window.CaptionHeight - close) / 2f));
            UiSlotParts.Pill(key, floating ? UiSlotSkin.Raised : Tile, close / 2f);
            var cross = key.transform.Find("Cross");
            if (cross != null) cross.gameObject.SetActive(false);
            Symbol(key.transform, "Dismiss", 0, Paper, (close - 19f) / 2f, (close - 19f) / 2f, 19f);
        }

        public static void Center(UiWindow window)
        {
            WindowType(window, true, true);
            window.Center();
            window.CloseWave = false;
            window.Draggable = false;
            window.ShowScrollbar = false;
            window.Panel.SetCornerRadius(24f);
            SlotClassicShadow.Set(window.Panel, true);
            window.Caption.SetBorderSize(0f);
            var accent = UiSlotSkin.Accent;
            if (window.TryGetComponent<SoundWindow>(out var sound))
            {
                var style = sound.Style;
                style.Waves = false;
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
            caption.characterSpacing = value.characterSpacing = 0f;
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

        // How wide an amount is at a font size of 1. Every digit counts as a 9, so that only the number of digits
        // changes it and the amounts keep their size from one round to the next.
        public static float Span(TextMeshProUGUI value, string written)
        {
            var text = (written ?? string.Empty).ToCharArray();
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsDigit(text[i]))
                    text[i] = '9';
            }
            value.characterSpacing = -1.5f;
            value.enableAutoSizing = false;
            value.fontSize = 100f;
            float wide = value.GetPreferredValues(new string(text), Mathf.Infinity, Mathf.Infinity).x;
            value.enableAutoSizing = true;
            return wide * .01f;
        }

        // Put the currency on the caption line. A long amount gets the full width of its column.
        public static void Amount(TextMeshProUGUI caption, TextMeshProUGUI value, TextMeshProUGUI code,
            float width, float height, float figure, TextAlignmentOptions align)
        {
            bool compact = height < 48f;
            float line = compact ? 25f : 27f;
            float cap = 17f;
            float y = (height - line - cap) * .5f;
            caption.fontStyle |= FontStyles.UpperCase;
            caption.characterSpacing = 7.5f;
            value.characterSpacing = -1.5f;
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
            // Smaller digits read better than condensed ones.
            value.fontSizeMax = figure;
            value.fontSizeMin = 6f;
            value.characterWidthAdjustment = 0f;
            UiSlotParts.Place(value, 0f, y + cap, width, line);
        }

        public static void Step(Button button, bool more, float side)
        {
            var box = button.GetComponent<RoundedBox>();
            UiSlotParts.Pill(box, Color.clear, side * .5f);
            SlotClassicIcon.Draw(button, more ? SlotClassicIcon.Kind.More : SlotClassicIcon.Kind.Less,
                side * (side < 48f ? .90f : .82f), Color.white);
        }
    }
}
