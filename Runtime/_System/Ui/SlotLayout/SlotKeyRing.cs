using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // Going through the menu and the page's windows from the keyboard: Tab moves a ring to the next button or box, Shift+Tab
    // to the one before, and Enter presses the button it is round. A box it comes to is ready to be typed in at once, and Tab
    // leaves it for the next one, keeping what was typed. Only for a player who has the game's keys switched on - see
    // Hotkeys.Enabled - and only once Tab has been pressed: a mouse moves no ring, and a press of the mouse puts it away.
    //
    // Read straight from the keyboard rather than bound, since Tab and Enter have to work while a box has the keys.
    internal class SlotKeyRing
    {
        private const float Thickness = 2f;

        private readonly List<Selectable> stops = new List<Selectable>();
        private readonly RectTransform holder;
        private readonly float room;
        private readonly Vector3[] corners = new Vector3[4];
        private RoundedBox ring;
        private Selectable on;
        private int typedAt = -10;

        /// <param name="over">What the ring is drawn in: over everything it goes round, and clipped where they are.</param>
        /// <param name="outset">How far outside what it goes round it is. Less than nothing is inside it.</param>
        public SlotKeyRing(RectTransform over, float outset)
        {
            holder = over;
            room = outset;
        }

        /// <summary>What the ring is round, or null while it is put away.</summary>
        public Selectable On => on;

        /// <summary>Whether Tab and Enter are read at all.</summary>
        public static bool Live => Hotkeys.Enabled && Keyboard.current != null;

        /// <summary>Puts it away. What opening and closing does: it comes back on the next Tab, at the first.</summary>
        public void Hide()
        {
            on = null;
            if (ring != null && ring.gameObject.activeSelf)
                ring.gameObject.SetActive(false);
        }

        /// <summary>Reads Tab and Enter. Every frame while what it goes through is open. Answers whether a key was taken.</summary>
        /// <param name="fill">Puts in the list what Tab goes through, in order. Asked only when Tab is pressed.</param>
        public bool Update(System.Action<List<Selectable>> fill)
        {
            if (!Live)
            {
                Hide();
                return false;
            }

            var keyboard = Keyboard.current;
            var typing = Typing();
            if (typing != null)
                typedAt = Time.frameCount;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Hide();

            if (on != null && !Usable(on))
                Hide();

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                stops.Clear();
                fill(stops);
                Move(typing != null ? typing : on, keyboard.shiftKey.isPressed ? -1 : 1);
                return true;
            }

            Place();

            // Not the Enter that ended typing, which the box has had already.
            if (on is Button button && typing == null && Time.frameCount - typedAt > 1
                && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                button.onClick.Invoke();
                return true;
            }

            return false;
        }

        private void Move(Selectable from, int way)
        {
            int count = stops.Count;
            int at = from != null ? stops.IndexOf(from) : -1;
            if (at < 0)
                at = way > 0 ? -1 : count;

            Selectable next = null;
            for (int i = 1; i <= count && next == null; i++)
            {
                var stop = stops[((at + way * i) % count + count) % count];
                if (Usable(stop))
                    next = stop;
            }

            // Let go of the box first, which keeps what was typed in it.
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null)
                events.SetSelectedGameObject(null);

            on = next;
            if (on is TMP_InputField field && events != null)
            {
                events.SetSelectedGameObject(field.gameObject);
                field.ActivateInputField();
            }

            Place();
        }

        private static bool Usable(Selectable stop) => stop != null && stop.isActiveAndEnabled && stop.IsInteractable();

        private static TMP_InputField Typing()
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            var field = selected != null ? selected.GetComponent<TMP_InputField>() : null;
            return field != null && field.isFocused ? field : null;
        }

        // Round it as it is now: a window scrolls, and a page is arranged again.
        private void Place()
        {
            if (on == null)
                return;

            Make();
            if (!ring.gameObject.activeSelf)
                ring.gameObject.SetActive(true);
            if (ring.transform.GetSiblingIndex() != holder.childCount - 1)
                ring.transform.SetAsLastSibling();

            var target = (RectTransform)on.transform;
            target.GetWorldCorners(corners);
            Vector2 low = holder.InverseTransformPoint(corners[0]);
            Vector2 high = holder.InverseTransformPoint(corners[2]);
            var rect = ring.rectTransform;
            rect.anchorMin = rect.anchorMax = holder.pivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = (low + high) * 0.5f;
            rect.sizeDelta = high - low + Vector2.one * (room * 2f);

            var box = on.GetComponent<RoundedBox>();
            float radius = box != null ? Mathf.Max(0f, box.RadiusTopLeft + room) : 0f;
            if (!Mathf.Approximately(ring.RadiusTopLeft, radius))
                ring.SetCornerRadius(radius);
        }

        private void Make()
        {
            if (ring != null)
                return;

            ring = UiWindowParts.Box(holder, "Key Ring");
            ring.raycastTarget = false;
            UiSlotParts.Pill(ring, new Color(1f, 1f, 1f, 0f), 0f);
            ring.SetBorderSize(Thickness);
            ring.SetBorderColor(SlotWindowLook.Focus);
        }
    }
}
