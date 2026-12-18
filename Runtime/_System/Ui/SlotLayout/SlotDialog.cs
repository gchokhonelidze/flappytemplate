using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // What the page asks the player: All in?, whether to play the free spins, and that they are over. A title, a figure, a few
    // lines and one button or two, in a UiWindow as wide as the sound window's and drawn as the windows are - see
    // SlotWindowLook. Made the first time something is asked.
    //
    // One of the buttons has a ring round it, the first to begin with. The arrows and Tab move it, as the mouse does, Enter
    // presses the one it is on, and Escape is the last one. Read straight from the keyboard rather than bound as hotkeys: a
    // dialog answers to Enter whether or not the player has the game's keys switched on.
    internal class SlotDialog
    {
        /// <summary>What is asked. Captions are written when it opens, in the player's language.</summary>
        public class Question
        {
            public string Title;

            /// <summary>The line the dialog is about: a stake, a count, a win.</summary>
            public string Figure;

            public readonly List<string> Lines = new List<string>();

            public string Yes;

            /// <summary>Null leaves one button, which is then the answer to everything.</summary>
            public string No;

            public Action OnYes;
            public Action OnNo;

            /// <summary>A press outside the window is No. Off for what should not be dismissed by a stray press.</summary>
            public bool OutsideIsNo = true;
        }

        private const float FigureHeight = 36f;
        private const float LineHeight = 24f;
        private const float Gap = 18f;
        private const float ButtonGap = 12f;
        private const float RingRoom = 4f;
        private const int MostLines = 3;

        private RectTransform root;
        private UiWindow window;
        private TextMeshProUGUI figure;
        private readonly List<TextMeshProUGUI> lines = new List<TextMeshProUGUI>();
        private Button yes;
        private Button no;
        private TextMeshProUGUI yesText;
        private TextMeshProUGUI noText;
        private RoundedBox ring;

        private Question asked;
        private float placedFor;
        private bool onYes;
        private int openedAt;
        private Vector2 pointer;

        public bool IsOpen => asked != null;

        public Question Asked => asked;

        public RectTransform Root => root;
        public bool Classic { get; set; }

        public void Build(Transform parent)
        {
            root = UiWindowParts.Rect(parent, "Question");
            root.SetAsLastSibling();
        }

        private void Make()
        {
            if (window != null)
                return;

            window = SlotWindowLook.Window(root, SlotWindowLook.AskWidth);
            window.OnCloseClicked.RemoveListener(Refuse);
            window.OnCloseClicked.AddListener(Refuse);
            SlotWindowLook.Outside(window, Outside);

            var content = window.Content;
            figure = SlotWindowLook.Label(content, "Figure", SlotWindowLook.FigureSize, TextAlignmentOptions.Center, SlotWindowLook.Positive, true);

            lines.Clear();
            for (int i = 0; i < MostLines; i++)
                lines.Add(SlotWindowLook.Label(content, "Line " + i.ToString(CultureInfo.InvariantCulture), SlotWindowLook.CaptionSize, TextAlignmentOptions.Center, SlotWindowLook.CaptionColor));

            // Before the buttons, so it is drawn behind them and shows round whichever it is on.
            ring = UiWindowParts.Box(content, "Ring");
            ring.raycastTarget = false;

            yes = SlotWindowLook.Button(content, "Yes", true, out yesText);
            no = SlotWindowLook.Button(content, "No", false, out noText);
            UiSlotParts.On(yes, () => Answer(true));
            UiSlotParts.On(no, () => Answer(false));
        }

        public void Open(Question question)
        {
            Make();
            UiSlotParts.PressWave(yes, !Classic);
            UiSlotParts.PressWave(no, !Classic);
            window.CloseWave = !Classic;
            if (Classic)
            {
                SlotClassic.Center(window);
                figure.color = UiSlotSkin.Accent;
                UiSlotParts.Pill(yes.GetComponent<RoundedBox>(), UiSlotSkin.Accent, 12f);
            }
            else if (window.Entrance != null)
                SlotClassic.WindowType(window, false);
            asked = question;
            onYes = true;
            openedAt = Time.frameCount;
            pointer = Pointer();

            Write();
            window.Open();
        }

        /// <summary>Puts it away unanswered.</summary>
        public void Close()
        {
            asked = null;
            if (window != null && window.IsOpen)
                window.Close();
        }

        private void Answer(bool agreed)
        {
            if (asked == null)
                return;

            // Closed first: an answer may ask the next thing.
            var action = agreed || asked.No == null ? asked.OnYes : asked.OnNo;
            Close();
            action?.Invoke();
        }

        private void Refuse() => Answer(false);

        private void Outside()
        {
            if (asked != null && asked.OutsideIsNo)
                Answer(false);
        }

        private void Write()
        {
            window.Title = asked.Title;
            figure.text = asked.Figure ?? string.Empty;
            yesText.text = asked.Yes;
            noText.text = asked.No ?? string.Empty;
            for (int i = 0; i < lines.Count; i++)
                lines[i].text = i < asked.Lines.Count ? asked.Lines[i] : string.Empty;

            SlotWindowLook.Fit(window, Place(SlotWindowLook.Inner(window)));
            float inner = SlotWindowLook.Inner(window);
            if (!Mathf.Approximately(placedFor, inner))
                Place(inner);

            Ring();
        }

        private float Place(float inner)
        {
            placedFor = inner;
            float y = 0f;

            bool any = figure.text.Length > 0;
            SlotWindowLook.Show(figure, any);
            if (any)
            {
                UiSlotParts.Place(figure, 0f, y, inner, FigureHeight);
                y += FigureHeight + 4f;
            }

            foreach (var line in lines)
            {
                bool on = line.text.Length > 0;
                SlotWindowLook.Show(line, on);
                if (!on)
                    continue;

                UiSlotParts.Place(line, 0f, y, inner, LineHeight);
                y += LineHeight;
            }

            y += Gap;
            bool two = asked.No != null;
            SlotWindowLook.Show(no, two);

            float each = two ? (inner - ButtonGap) * 0.5f : inner;
            UiSlotParts.Place(yes, 0f, y, each, SlotWindowLook.ButtonHeight);
            UiSlotParts.Place(no, each + ButtonGap, y, each, SlotWindowLook.ButtonHeight);
            return y + SlotWindowLook.ButtonHeight;
        }

        /// <summary>Reads the keys. Every frame while it is open.</summary>
        public void Update()
        {
            if (asked == null)
                return;

            // A button left selected would be pressed by Enter as well, by the event system: Max, whose press opened this.
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null)
                events.SetSelectedGameObject(null);

            if (!Mathf.Approximately(placedFor, SlotWindowLook.Inner(window)))
            {
                Place(SlotWindowLook.Inner(window));
                Ring();
            }

            Hover();

            // Not on the frame it was opened: the key that did it is still down.
            var keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedAt)
                return;

            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                Focus(true);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                Focus(false);
            else if (keyboard.tabKey.wasPressedThisFrame)
                Focus(!onYes);

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Answer(false);
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                (onYes ? yes : no).onClick.Invoke();
        }

        // The ring follows the mouse when the mouse moves, and not while it only lies there: a pointer resting on one button
        // would otherwise take the ring back from the arrows every frame.
        private void Hover()
        {
            var at = Pointer();
            if (at == pointer)
                return;

            pointer = at;

            var canvas = root.GetComponentInParent<Canvas>();
            var top = canvas != null ? canvas.rootCanvas : null;
            var camera = top != null && top.renderMode != RenderMode.ScreenSpaceOverlay ? top.worldCamera : null;

            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)yes.transform, at, camera))
                Focus(true);
            else if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)no.transform, at, camera))
                Focus(false);
        }

        private static Vector2 Pointer()
        {
            var mouse = Mouse.current;
            return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
        }

        private void Focus(bool first)
        {
            first |= asked != null && asked.No == null;
            if (onYes == first)
                return;

            onYes = first;
            Ring();
        }

        private void Ring()
        {
            var button = (RectTransform)(onYes ? yes : no).transform;
            UiSlotParts.Place(
                ring,
                button.anchoredPosition.x - RingRoom,
                -button.anchoredPosition.y - RingRoom,
                button.sizeDelta.x + RingRoom * 2f,
                button.sizeDelta.y + RingRoom * 2f);

            UiSlotParts.Pill(ring, new Color(1f, 1f, 1f, 0f), button.GetComponent<RoundedBox>().RadiusTopLeft + RingRoom);
            ring.SetBorderSize(2f);
            ring.SetBorderColor(SlotWindowLook.Focus);
        }
    }
}
