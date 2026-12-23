using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // The preview uses :active and :hover independently. There is no click impulse:
    // hold at 94% until release, even if a click never follows the press.
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class SlotClassicButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        internal const float PressShrink = .06f;

        internal UiSlotLayout PlayOwner { get; set; }

        private Button button;
        private RectTransform rect;
        private Selectable.Transition transition;
        private bool menu, inside, down;
        private float press, brightness;
        private Coroutine motion;
        private Vector3 restScale;
        private Vector2 restPosition, lastPosition;
        private Graphic[] graphics;
        private Color[] original, applied;

        internal static void Set(Button target, bool classic, bool menu = false)
        {
            if (!Application.isPlaying)
                return;
            if (!target.TryGetComponent<SlotClassicButton>(out var effect))
            {
                if (!classic)
                    return;
                effect = target.gameObject.AddComponent<SlotClassicButton>();
                effect.button = target;
                effect.rect = (RectTransform)target.transform;
                effect.transition = target.transition;
            }
            effect.menu = menu;
            effect.enabled = classic;
            target.transition = classic ? Selectable.Transition.None : effect.transition;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            inside = true;
            Animate();
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (PlayOwner != null) PlayOwner.ExitPlayPointer(e.pointerId);
            inside = false;
            Animate();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !button.isActiveAndEnabled)
                return;
            if ((PlayOwner != null && PlayOwner.TrySkipSpin()) || !button.IsInteractable())
                return;
            if (PlayOwner != null) PlayOwner.BeginPlayPointer(e.pointerId);
            inside = down = true;
            Animate();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left)
                return;
            if (PlayOwner != null) PlayOwner.EndPlayPointer(e.pointerId);
            down = false;
            Animate();
        }

        private void Animate()
        {
            if (motion != null)
                StopCoroutine(motion);
            bool over = inside && button.IsInteractable();
            float target = over && down ? 1f : 0f;
            float hover = over ? 1f : 0f;
            motion = null;
            if (press == target && brightness == hover)
                return;
            if (press == 0f)
            {
                restScale = rect.localScale;
                lastPosition = restPosition = rect.anchoredPosition;
            }
            if (graphics == null)
            {
                graphics = GetComponentsInChildren<Graphic>(true);
                original = new Color[graphics.Length];
                applied = new Color[graphics.Length];
            }
            motion = StartCoroutine(Transition(target, hover));
        }

        // CSS ease = cubic-bezier(.25,.1,.25,1). Shorten a reversed transition
        // proportionally so a quick tap never plays a full press after release.
        private static float Ease(float x)
        {
            if (x >= 1f) return 1f;
            float t = x;
            for (int i = 0; i < 5; i++)
                t -= (t * (.75f + t * (t - .75f)) - x) / (.75f + t * (3f * t - 1.5f));
            return t * (.3f + t * (2.4f - 1.7f * t));
        }

        private IEnumerator Transition(float target, float hover)
        {
            float start = Time.unscaledTime;
            float from = press, tint = brightness;
            float duration = .12f * Mathf.Abs(target - from);
            float fade = .16f * Mathf.Abs(hover - tint);
            do
            {
                yield return null;
                if (!button.IsInteractable())
                    target = hover = 0f;
                float elapsed = Time.unscaledTime - start;
                Scale(elapsed >= duration ? target : Mathf.Lerp(from, target, Ease(elapsed / duration)));
                Tint(elapsed >= fade ? hover : Mathf.Lerp(tint, hover, Ease(elapsed / fade)));
            } while (press != target || brightness != hover);
            motion = null;
        }

        private void Scale(float amount)
        {
            if (press == amount) return;
            // Most slot rects have a top-left pivot. Keep their visual center fixed
            // without modifying the anchors or moving a freshly laid out button back.
            if (rect.anchoredPosition != lastPosition)
                restPosition = rect.anchoredPosition;
            press = amount;
            float shrink = PressShrink * amount;
            rect.localScale = new Vector3(restScale.x * (1f - shrink), restScale.y * (1f - shrink), restScale.z);
            lastPosition = restPosition + Vector2.Scale(rect.rect.center, restScale) * shrink;
            rect.anchoredPosition = lastPosition;
        }

        private void Tint(float amount)
        {
            if (brightness == amount) return;
            for (int i = 0; i < graphics.Length; i++)
            {
                var part = graphics[i];
                if (part == null) continue;
                var box = part as RoundedBox;
                Color current = box != null ? box.FillColor : part.color;
                // A selection, toggle or game state change may repaint a hovered control.
                if (brightness == 0f || current != applied[i])
                    original[i] = current;
                Color value = original[i];
                if (menu && part.gameObject == gameObject)
                    value = Color.Lerp(value, Color.Lerp(UiSlotSkin.Popover, UiSlotSkin.Accent, .14f), amount);
                float boost = 1f + .2f * amount;
                applied[i] = new Color(Mathf.Min(1f, value.r * boost), Mathf.Min(1f, value.g * boost),
                    Mathf.Min(1f, value.b * boost), value.a);
                if (box != null) box.FillColor = applied[i];
                else part.color = applied[i];
            }
            brightness = amount;
        }

        private void OnDisable()
        {
            if (PlayOwner != null) PlayOwner.CancelPlayHold();
            if (motion != null) StopCoroutine(motion);
            motion = null;
            inside = down = false;
            Scale(0f);
            Tint(0f);
        }
    }
}
