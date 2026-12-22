using System;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    /// <summary>Game-owned UI inside the Classic How to play window. All distances are in window units.</summary>
    public sealed class SlotHowToPlayContext
    {
        private readonly UiSlotLayout owner;
        private readonly UiWindow window;
        private readonly RectTransform parent;
        private readonly Canvas canvas;
        private bool built, layingOut, disposed, scrolling;
        private float height = -1f;
        private float minimum, lastOffset, start, destination, elapsed;
        private Rect safeArea;
        private Vector2 screen;
        private Vector2 parentSize;
        private float pageUnit;
        private Vector3 preferences;

        /// <summary>Place scrolling game UI here, measuring down from its top edge.</summary>
        public RectTransform Content { get; }
        /// <summary>A sibling of the scroll clip. Inactive when its height is zero.</summary>
        public RectTransform FixedHeader { get; }
        public bool IsOpen { get; private set; }
        public float AvailableWidth => window.ClipArea.rect.width;
        public float AvailableHeight => window.ClipArea.rect.height;
        public float MaxScrollOffset => Mathf.Max(0f, window.Content.rect.height - AvailableHeight);
        public float ScrollOffset => window.IsScrolling ? Mathf.Clamp(window.Content.anchoredPosition.y, 0f, MaxScrollOffset) : 0f;

        /// <summary>Called after building, on every opening, on resize and on explicit refresh.</summary>
        public event Action LayoutChanged;
        public event Action Opened;
        public event Action Closed;
        public event Action Disposed;
        /// <summary>Distance down from the top. Also sent after layout so tabs can update their highlights.</summary>
        public event Action<float> ScrollChanged;

        internal SlotHowToPlayContext(UiSlotLayout layout, UiWindow modal)
        {
            owner = layout;
            parent = (RectTransform)layout.transform;
            canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
            window = modal;
            Content = Root("Guide Content");
            FixedHeader = Root("Guide Header");
        }

        private RectTransform Root(string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.SetActive(false);
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            return rect;
        }

        private Vector3 Preferences => new Vector3(owner.HowToPlayWidth, owner.HowToPlayHeight, owner.HowToPlayHeaderHeight);

        // Intersect in layout coordinates. A layout may already be inset from the physical screen.
        private Rect SafeRect()
        {
            var area = parent.rect;
            if (canvas.renderMode == RenderMode.WorldSpace || safeArea.width <= 0 || safeArea.height <= 0)
                return area;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safeArea.min, camera, out var low) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safeArea.max, camera, out var high))
                return area;
            low = Vector2.Max(area.min, low);
            high = Vector2.Min(area.max, high);
            return high.x > low.x && high.y > low.y ? Rect.MinMaxRect(low.x, low.y, high.x, high.y) : area;
        }

        internal void Show(float unit)
        {
            IsOpen = true;
            Content.SetParent(window.Content, false);
            FixedHeader.SetParent(window.Viewport, false);
            window.Scroller.onValueChanged.AddListener(OnScroll);
            Resize(unit, true);
        }

        internal void Resize(float unit, bool opening = false, bool refresh = false)
        {
            if (!IsOpen || layingOut) return;
            if (!opening && !refresh && pageUnit == unit && parentSize == parent.rect.size &&
                preferences == Preferences && safeArea == Screen.safeArea &&
                screen.x == Screen.width && screen.y == Screen.height) return;
            pageUnit = unit;
            parentSize = parent.rect.size;
            layingOut = true;
            try
            {
                float offset = opening ? 0 : ScrollOffset;
                safeArea = Screen.safeArea;
                screen = new Vector2(Screen.width, Screen.height);
                preferences = Preferences;
                var safe = SafeRect();
                // Leave the same exterior gutters as Classic, even on very short landscape screens.
                float scale = Mathf.Min(unit, Mathf.Min(safe.width / 180f, safe.height / 160f));
                if (scale <= 0f) scale = unit;
                float room = safe.width / scale;
                float width = Mathf.Min(preferences.x > 0 ? preferences.x : 408f, room - 24f);
                width = Mathf.Max(156f, width);
                float pad = room <= 420f ? 16f : 24f;
                float limit = Mathf.Min(safe.height / scale - 26f, (parent.rect.height - 2f * window.ScreenMargin) / scale);
                float chrome = window.ChromeHeight + pad;
                limit = Mathf.Max(chrome + 24f, limit);
                float max = preferences.y > 0 ? Mathf.Clamp(preferences.y, chrome + 24f, limit) : limit;
                float tabs = Mathf.Clamp(preferences.z, 0f, max - chrome - 24f);
                minimum = preferences.y > 0 ? max : chrome + tabs + 1f;

                window.SetScale(scale);
                window.Rect.localScale = window.RestScale;
                window.Rect.anchoredPosition = safe.center - parent.rect.center;
                window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                window.MaxHeight = max;
                window.SetContentPadding(pad, tabs, pad, pad);
                UiWindowParts.Stretch(window.TitleText.rectTransform, pad, 0f, pad + 42f, 0f);
                window.CloseBox.rectTransform.anchoredPosition = new Vector2(-pad, -21f);
                UiWindowParts.TopStrip(FixedHeader, tabs, pad, 0f);
                Fit(offset, opening);
                FixedHeader.gameObject.SetActive(tabs > 0f);
                Content.gameObject.SetActive(true);
                if (!built)
                {
                    built = true;
                    owner.HowToPlayContent(this);
                }
                if (!IsOpen) return;
                LayoutChanged?.Invoke();
                if (!IsOpen) return;
                LayoutRebuilder.ForceRebuildLayoutImmediate(Content);
                Notify(true);
                if (opening && IsOpen) Opened?.Invoke();
            }
            finally { layingOut = false; }
        }

        // FitTo owns the scroll mask, clamping, padding and ScrollRect. It resets the offset
        // when fitting, so restore the reader's place after the grid has applied its new size.
        private void Fit(float offset, bool opening = false)
        {
            scrolling = false;
            var scroller = window.Scroller;
            scroller.StopMovement();
            float wanted = window.ChromeHeight + window.ContentPaddingTop + window.ContentPaddingBottom + height;
            window.FitTo(height < 0 ? window.MaxHeight : Mathf.Max(minimum, wanted));
            if (opening) window.Open();
            LayoutRebuilder.ForceRebuildLayoutImmediate(window.Rect);
            UiSlotParts.Place(Content, 0, 0, AvailableWidth, height < 0 ? AvailableHeight : height);
            SetOffset(offset);
        }

        /// <summary>Report the full document height, including content below the fold.</summary>
        public void SetContentHeight(float value)
        {
            if (disposed || !float.IsFinite(value)) return;
            value = Mathf.Max(0f, value);
            if (Mathf.Approximately(value, height)) return;
            height = value;
            if (!IsOpen) return;
            float previous = AvailableHeight;
            Fit(ScrollOffset);
            if (layingOut) return;
            if (!Mathf.Approximately(previous, AvailableHeight))
                Resize(pageUnit, refresh: true);
            else
                Notify(true);
        }

        /// <summary>Top edge of a descendant, measured from the top of Content.</summary>
        public float OffsetOf(RectTransform target)
        {
            if (target == null || !target.IsChildOf(Content))
                throw new ArgumentException("Expected an element inside the guide content.", nameof(target));
            var top = target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMax));
            return Content.rect.yMax - Content.InverseTransformPoint(top).y;
        }

        public void ScrollTo(RectTransform target, bool smooth = true)
        {
            if (IsOpen) ScrollTo(OffsetOf(target), smooth);
        }

        public void ScrollTo(float offset, bool smooth = true)
        {
            if (!IsOpen || !float.IsFinite(offset)) return;
            window.Scroller.StopMovement();
            start = ScrollOffset;
            destination = Mathf.Clamp(offset, 0f, MaxScrollOffset);
            elapsed = 0f;
            scrolling = smooth && !Mathf.Approximately(start, destination);
            if (!scrolling) SetOffset(destination);
        }

        private void SetOffset(float offset)
        {
            if (window.IsScrolling)
                window.Content.anchoredPosition = new Vector2(0f, Mathf.Clamp(offset, 0f, MaxScrollOffset));
            Notify(false);
        }

        private void Notify(bool force)
        {
            float current = ScrollOffset;
            if (!force && (layingOut || Mathf.Approximately(lastOffset, current))) return;
            lastOffset = current;
            ScrollChanged?.Invoke(current);
        }

        private void OnScroll(Vector2 _)
        {
            if (layingOut || Mathf.Approximately(lastOffset, ScrollOffset)) return;
            scrolling = false;
            Notify(false);
        }

        internal void Update(float unit)
        {
            if (!IsOpen) return;
            if (preferences != Preferences || safeArea != Screen.safeArea ||
                screen.x != Screen.width || screen.y != Screen.height)
                Resize(unit);
            if (!scrolling) return;
            // A wheel or a finger takes over immediately, including before ScrollRect.LateUpdate.
            if (!Mathf.Approximately(lastOffset, ScrollOffset))
            {
                OnScroll(default);
                return;
            }
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Min(1f, elapsed / .25f);
            scrolling = t < 1f;
            SetOffset(Mathf.Lerp(start, destination, 1f - (1f - t) * (1f - t) * (1f - t)));
        }

        internal void Hide()
        {
            if (!IsOpen) return;
            IsOpen = scrolling = false;
            window.Scroller.StopMovement();
            window.Scroller.onValueChanged.RemoveListener(OnScroll);
            // Keep game objects out of the shared window's styling and layout passes on other pages.
            Park(Content);
            Park(FixedHeader);
            Closed?.Invoke();
        }

        private void Park(RectTransform root)
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (owner.isActiveAndEnabled) root.SetParent(parent, false);
        }

        internal void Release()
        {
            if (disposed) return;
            disposed = true;
            try { Disposed?.Invoke(); }
            finally
            {
                LayoutChanged = Opened = Closed = Disposed = null;
                ScrollChanged = null;
                if (Content != null) UiWindowParts.Discard(Content.gameObject);
                if (FixedHeader != null) UiWindowParts.Discard(FixedHeader.gameObject);
            }
        }
    }
}
