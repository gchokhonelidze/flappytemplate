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
                    UiWindowSeed.Backdrop(window.Backdrop);
                    popup = null;
                }
                return;
            }

            popup = window;
            window.ShowScrollbar = false;
            window.Draggable = false;
            window.Transition = EWindowTransition.Fade;
            window.Backdrop.color = Color.clear;
            UiSlotParts.Pill(window.Panel, UiSlotSkin.Popover, 20f);
            window.Caption.SetBorderSize(0f);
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
            float scale = Mathf.Min(.73f * unit, (size.x - 2f * margin) / rect.rect.width);
            float bottom = barTop - margin;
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
