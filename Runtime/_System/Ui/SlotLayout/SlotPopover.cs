using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // Keep UiWindow's scrolling, focus, hotkeys and outside dismissal. Only the two
    // windows opened directly from the control bar follow their launching key.
    internal sealed class SlotPopover
    {
        private UiWindow popup;
        private RectTransform key;
        private float barTop;
        private float unit;
        private float captionHeight;
        private float width;
        private Vector4 padding;
        private float landscapeWidth = 340f;

        public void AutoWidth(bool simple)
        {
            float target = simple ? 470f : 640f;
            if (landscapeWidth == target) return;
            landscapeWidth = target;
            if (popup != null) Place();
        }

        public bool Enabled { get; set; }

        public void Anchor(Button button, float top, float scale)
        {
            key = (RectTransform)button.transform;
            barTop = top;
            unit = scale;
            if (popup != null && popup.IsOpen)
                Place();
        }

        public void Prepare(UiWindow window)
        {
            window.CloseWave = !Enabled;
            if (!Enabled)
            {
                if (popup != null)
                {
                    window.Rect.pivot = Vector2.one * .5f;
                    window.Center();
                    var tip = window.Rect.Find("Popover Tip");
                    if (tip != null)
                        tip.gameObject.SetActive(false);
                    window.MaxHeight = 0f;
                    window.FixedOnScreen = true;
                    window.ShowScrollbar = true;
                    window.Transition = EWindowTransition.ScaleFade;
                    UiWindowSeed.Panel(window.Panel);
                    UiWindowSeed.Caption(window.Caption);
                    UiWindowSeed.Title(window.TitleText);
                    UiWindowSeed.Close(window.CloseBox);
                    var symbol = window.CloseBox.transform.Find("Dismiss");
                    if (symbol != null) symbol.gameObject.SetActive(false);
                    var cross = window.CloseBox.transform.Find("Cross");
                    if (cross != null) cross.gameObject.SetActive(true);
                    window.CaptionHeight = captionHeight;
                    window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                    window.SetContentPadding(padding.x, padding.y, padding.z, padding.w);
                    SlotClassicShadow.Set(window.Panel, false);
                    UiWindowSeed.Backdrop(window.Backdrop);
                    popup = null;
                }
                return;
            }

            if (popup == null)
            {
                captionHeight = window.CaptionHeight;
                width = window.Rect.rect.width;
                padding = new Vector4(window.ContentPaddingLeft, window.ContentPaddingTop,
                    window.ContentPaddingRight, window.ContentPaddingBottom);
            }
            popup = window;
            window.ShowScrollbar = false;
            window.Draggable = false;
            window.Transition = EWindowTransition.Fade;
            window.Backdrop.color = Color.clear;
            UiSlotParts.Pill(window.Panel, UiSlotSkin.Popover, 18f);
            SlotClassicShadow.Set(window.Panel, true);
            SlotClassic.Header(window, true);
            window.CloseBox.transform.Find("Dismiss").gameObject.SetActive(true);
            window.Rect.pivot = new Vector2(.5f, 0f);
            Place();
        }

        private void Place()
        {
            if (key == null || unit <= 0f)
                return;

            var rect = popup.Rect;
            var root = (RectTransform)rect.parent;
            var size = root.rect.size;
            float margin = 10f * unit;
            float scale = unit;
            bool landscape = size.y <= 430f * unit && size.x > size.y;
            float desired = landscape ? landscapeWidth : 340f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(desired, size.x / unit - 20f));
            float bottom = barTop;
            if (scale <= 0f || bottom <= margin)
                return;

            popup.SetScale(scale);
            popup.MaxHeight = (bottom - margin) / scale;
            float room = Mathf.Max(0f, (size.x - rect.rect.width * scale) * .5f - margin);
            float x = root.InverseTransformPoint(key.TransformPoint(key.rect.center)).x - root.rect.center.x;
            float center = Mathf.Clamp(x, -room, room);
            rect.anchoredPosition = new Vector2(center, size.y * .5f - bottom);
            float limit = rect.rect.width * .5f - 24f;
            SlotClassic.Pointer(rect, Mathf.Clamp((x - center) / scale, -limit, limit), 1f);
        }
    }
}
