using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // The little key cap in the corner of a button, saying which key presses it.
    //
    //     Add Component -> UI -> Ui Hotkey Mark
    //
    // Dropped on a button that already has a UiHotkey it needs nothing at all - it takes the key from that. On
    // anything else, name the key yourself.
    //
    // It **hides itself while hotkeys are switched off**, and while nothing is bound to the key, which is the whole
    // reason it is a component rather than a label somebody typed: a badge saying "D" on a game where D does
    // nothing is worse than no badge, and the setting behind it is the player's to change at any moment.
    //
    // It **lights when the key is hit**, and stays lit long enough to be seen however short the tap: a press is answered on
    // the control itself and not only in the hotkeys window. A key whose button cannot be pressed just then does nothing, and
    // its badge does not light either.
    //
    //     UiHotkeyMark.On(button, KeyCode.B);      // from code, in the button's corner by itself
    //
    // Put it in the corner of the button - a rect anchored to the top right, thirty units or so square - and leave
    // the rest to the style fields. It draws its own cap, so it wants an empty RectTransform rather than a Panel.
    [AddComponentMenu("UI/Ui Hotkey Mark")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UiHotkeyMark : MonoBehaviour
    {
        private const string PlateName = "Plate";
        private const string FaceName = "Face";
        private const string ArrowName = "Arrow";
        private const string InsideName = "Inside";

        [Tooltip("The key to show. None takes it from a Ui Hotkey on this object or its parents, which is the usual case.")]
        [SerializeField]
        private KeyCode key = KeyCode.None;

        [Header("Look")]
        public Color Fill = new Color(0.91f, 0.77f, 0.36f);

        [Tooltip("While the key is held down.")]
        public Color DownFill = new Color(0.99f, 0.89f, 0.53f);

        public Color TextColor = new Color(0.20f, 0.15f, 0.32f);

        public Color DownTextColor = new Color(0.20f, 0.15f, 0.32f);

        public Color Border = Color.clear;

        public Color DownBorder = Color.clear;

        [Tooltip("Never less than a pixel of the screen, unless it is nothing.")]
        [Min(0f)]
        public float BorderSize;

        [Tooltip("Stretched over a button rather than placed by hand: it draws its cap in the button's top right corner, at a size that goes with the button's. What On makes.")]
        [SerializeField]
        private bool inCorner;

        [Tooltip("How tall a cap in a corner is.")]
        [Min(6f)]
        public float CornerHeight = 15f;

        [Min(0f)]
        public float CornerRadius = 6f;

        [Min(1f)]
        public float TextSize = 16f;

        public TMP_FontAsset Font;

        public FontStyles TextStyle = FontStyles.Bold;

        [Header("When to show")]
        [Tooltip("Hide while nothing is bound to the key. On is nearly always right - a badge for a key that does nothing is a promise the game does not keep.")]
        [SerializeField]
        private bool hideWhenUnbound = true;

        [Tooltip("Hide while the player has hotkeys switched off. On for the same reason.")]
        [SerializeField]
        private bool hideWhenOff = true;

        // How long a hit is shown for at least, and how long it takes to go.
        private const float HitSeconds = 0.16f;
        private const float FadeSeconds = 0.22f;
        private const float HitGrow = 0.12f;

        // How far past the button's corner a cap there is, as a share of its height: on the corner rather than inside it, so as
        // not to be on what the button says, and the same on a small button as on a big one.
        private const float CornerOver = 0.25f;

        // The border is a box and what is in it another over that, rather than one box with a border: a box smooths its outer
        // edge, and the edge where its border meets its fill is cut off hard, which on a cap this small is all there is of it.
        private RoundedBox plate;
        private RoundedBox inside;
        private TextMeshProUGUI face;
        private CanvasGroup group;
        private Hotkey followed;
        private bool hidden;
        private bool built;
        private bool listening;
        private bool held;
        private bool lit;
        private float fadeFrom;
        private bool unplaced;
        private Canvas canvas;
        private float pixels;

        /// <summary>Puts a mark on a button, in its top right corner, or finds the one it has.</summary>
        /// <param name="key">None takes it from a <see cref="UiHotkey"/> on the button.</param>
        public static UiHotkeyMark On(Component target, KeyCode key = KeyCode.None)
        {
            if (target == null)
                return null;

            var rect = UiWindowParts.Rect(target.transform, "Hotkey Mark");
            UiWindowParts.Stretch(rect, 0f, 0f, 0f, 0f);
            UiWindowParts.Ignore(rect, true);
            rect.SetAsLastSibling();

            var mark = rect.GetComponent<UiHotkeyMark>();
            if (mark == null)
                mark = rect.gameObject.AddComponent<UiHotkeyMark>();

            mark.inCorner = true;
            mark.unplaced = true;
            mark.followed = null;
            mark.Key = key;
            return mark;
        }

        /// <summary>Off for now, whatever the key is.</summary>
        public bool Hidden
        {
            get => hidden;
            set
            {
                if (hidden == value)
                    return;

                hidden = value;
                Refresh();
            }
        }

        // Shows this binding and no other on the same key: what a key was bound to last is not always what this button does.
        // Switched off it is still shown, for a page that switches them all off while it is asking something.
        internal void Follow(Hotkey binding)
        {
            followed = binding;
            key = binding != null ? binding.Key : KeyCode.None;
            unplaced = true;
            Refresh();
        }

        /// <summary>The key this shows. None takes it from a <see cref="UiHotkey"/> above it.</summary>
        public KeyCode Key
        {
            get => Bound();
            set
            {
                key = value;
                Refresh();
            }
        }

        void OnEnable()
        {
            EnsureBuilt();
            Listen(true);
            Refresh();
        }

        void OnDisable()
        {
            Listen(false);
            held = false;
            lit = false;
        }

        void OnRectTransformDimensionsChange() => unplaced = true;

        void LateUpdate()
        {
            if (!built)
                return;

            // A page drawn at another scale keeps every rect in it as it was.
            if (unplaced || !Mathf.Approximately(pixels, Pixels()))
            {
                unplaced = false;
                Edges();
                Place();
            }

            if (!lit)
                return;

            float heat = held ? 1f : 1f - Mathf.Clamp01((Time.unscaledTime - fadeFrom) / FadeSeconds);
            lit = heat > 0f;
            Heat(heat);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Deferred, and by a named method rather than a closure so the same call is not queued twice for one
            // edit. OnValidate is not allowed to make or destroy anything, and building the cap does both.
            UnityEditor.EditorApplication.delayCall -= ValidateDeferred;
            UnityEditor.EditorApplication.delayCall += ValidateDeferred;
        }

        private void ValidateDeferred()
        {
            if (this == null)
                return;

            EnsureBuilt();
            Refresh();
        }
#endif

        /// <summary>Makes the cap and the label, or picks up the ones already there.</summary>
        public void EnsureBuilt()
        {
            if (built && plate != null && inside != null && face != null)
                return;

            plate = UiWindowParts.Box(transform, PlateName);
            inside = UiWindowParts.Box(plate.transform, InsideName);
            inside.transform.SetAsFirstSibling();
            inside.raycastTarget = false;
            face = UiWindowParts.Label(plate.transform, FaceName);

            if (!inCorner)
                UiWindowParts.Stretch(plate.rectTransform, 0f, 0f, 0f, 0f);
            UiWindowParts.Stretch(face.rectTransform, 1f, 0f, 1f, 0f);

            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            built = true;
        }

        /// <summary>Reads the binding again: whether to show at all, what to print, and whether the key is down.</summary>
        public void Refresh()
        {
            if (!built || plate == null || face == null)
                return;

            var wanted = Bound();
            var binding = followed ?? Hotkeys.Find(wanted);

            // Never where there is nothing to press it with, whatever the two fields say.
            bool on = Hotkeys.Shown && (!hideWhenOff || Hotkeys.Enabled);
            bool has = !hideWhenUnbound || (followed != null ? followed.IsBound : binding != null && binding.Enabled);

            // In the editor with nothing running there is no registry to have bound anything, and a badge that can
            // never be seen cannot be placed or styled. So it is drawn on the key it was given - a game never gets
            // here, because a game is playing.
            bool preview = !Application.isPlaying && wanted != KeyCode.None;

            bool visible = !hidden && wanted != KeyCode.None && (preview || (on && has));

            if (plate.gameObject.activeSelf != visible)
                plate.gameObject.SetActive(visible);

            if (!visible)
                return;

            // Let go of while nobody was told: a binding taken away in the middle of a press.
            if (held && (binding == null || !binding.IsDown))
                Let();

            Edges();

            // The badge says which key, it is not a second way to press it: the button underneath has to keep the
            // click, and a cap that took one would leave a dead spot in the corner of the control.
            plate.raycastTarget = false;

            // An arrow is drawn: the word for it is too long for a cap, and the sign is in few fonts.
            float turn = Turn(wanted);
            bool arrow = !float.IsNaN(turn);

            face.text = arrow ? string.Empty : HotkeyCaps.Name(wanted);
            face.font = Font != null ? Font : face.font;
            face.fontSize = TextSize;
            face.fontStyle = TextStyle;
            face.alignment = TextAlignmentOptions.Center;
            face.raycastTarget = false;

            // A key called Page Up in the corner of a button shrinks rather than spilling out of the cap.
            face.enableAutoSizing = true;
            face.fontSizeMin = Mathf.Max(6f, TextSize * 0.5f);
            face.fontSizeMax = TextSize;
            face.textWrappingMode = TextWrappingModes.NoWrap;

            if (inCorner)
                Place();
            Arrow(arrow, turn);
            Heat(lit ? (held ? 1f : 1f - Mathf.Clamp01((Time.unscaledTime - fadeFrom) / FadeSeconds)) : 0f);
        }

        // Pixels of the screen per unit of this.
        private float Pixels()
        {
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();

            var top = canvas != null ? canvas.rootCanvas : null;
            if (top == null || top.transform.lossyScale.x <= 0f)
                return 1f;

            return Mathf.Max(0.01f, top.scaleFactor * transform.lossyScale.x / top.transform.lossyScale.x);
        }

        // Every edge is smoothed over exactly one pixel of the screen, however far the page is drawn up.
        private void Edges()
        {
            pixels = Pixels();
            float one = 1f / pixels;
            float border = BorderSize > 0f ? Mathf.Max(1f, Mathf.Round(BorderSize * pixels)) * one : 0f;
            float radius = Mathf.Max(0f, CornerRadius);

            plate.FillGradientMode = EFillGradient.None;
            plate.SetBorderSize(0f);
            plate.SetCornerRadius(radius);
            plate.EdgeSoftness = one;

            if (inside.gameObject.activeSelf != border > 0f)
                inside.gameObject.SetActive(border > 0f);
            UiWindowParts.Stretch(inside.rectTransform, border, border, border, border);
            inside.FillGradientMode = EFillGradient.None;
            inside.SetBorderSize(0f);
            inside.SetCornerRadius(Mathf.Max(0f, radius - border));
            inside.EdgeSoftness = one;
        }

        // The cap in the corner of what this is stretched over, its edges on the edges of the screen's pixels.
        private void Place()
        {
            if (!inCorner || plate == null || !plate.gameObject.activeSelf)
                return;

            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 1f || size.y <= 1f)
                return;

            float tall = CornerHeight;
            float wide = tall;

            face.fontSizeMax = tall * 0.64f;
            face.fontSizeMin = tall * 0.4f;
            if (face.text != null && face.text.Length > 1)
            {
                face.enableAutoSizing = false;
                face.fontSize = face.fontSizeMax;
                wide = Mathf.Max(tall, face.GetPreferredValues(face.text, Mathf.Infinity, Mathf.Infinity).x + tall * 0.6f);
                face.enableAutoSizing = true;
                wide = Mathf.Min(wide, size.x * 0.8f);
            }

            float over = tall * CornerOver;
            float one = 1f / pixels;
            tall = Mathf.Round(tall * pixels) * one;
            wide = Mathf.Max(tall, Mathf.Round(wide * pixels) * one);

            // Grown about its middle when it is hit, so it is placed by that.
            var rect = plate.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(over - wide * 0.5f, over - tall * 0.5f);

            var top = canvas != null ? canvas.rootCanvas : null;
            if (top != null && top.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                var at = rect.position;
                var corner = new Vector2(at.x - wide * pixels * 0.5f, at.y - tall * pixels * 0.5f);
                rect.position = new Vector3(at.x + Mathf.Round(corner.x) - corner.x, at.y + Mathf.Round(corner.y) - corner.y, at.z);
            }

            // Half a pixel in all round: the smoothing is outwards from here, and so ends half a pixel past the edge.
            rect.sizeDelta = new Vector2(wide - one, tall - one);
        }

        // Which way an arrow key points, as a turn from pointing right. Not a number for any other key.
        private static float Turn(KeyCode which)
        {
            switch (which)
            {
                case KeyCode.RightArrow: return 0f;
                case KeyCode.UpArrow: return 90f;
                case KeyCode.LeftArrow: return 180f;
                case KeyCode.DownArrow: return -90f;
                default: return float.NaN;
            }
        }

        private void Arrow(bool on, float turn)
        {
            var found = plate.transform.Find(ArrowName) as RectTransform;
            if (found == null && !on)
                return;

            var holder = found != null ? found : UiWindowParts.Rect(plate.transform, ArrowName);
            if (holder.gameObject.activeSelf != on)
                holder.gameObject.SetActive(on);
            if (!on)
                return;

            float tall = plate.rectTransform.rect.height;
            float span = tall * 0.54f;
            float stroke = Mathf.Max(1f / pixels, tall * 0.07f);
            UiWindowParts.Pin(holder, Middle, new Vector2(span, span), Vector2.zero);
            holder.localRotation = Quaternion.Euler(0f, 0f, turn);

            float head = span * 0.55f;
            float lift = head * 0.3535f - stroke * 0.25f;
            Stroke(holder, "A", span, stroke, Vector2.zero, 0f);
            Stroke(holder, "B", head, stroke, new Vector2(span * 0.5f - lift - stroke * 0.5f, lift), -45f);
            Stroke(holder, "C", head, stroke, new Vector2(span * 0.5f - lift - stroke * 0.5f, -lift), 45f);
        }

        private void Stroke(RectTransform holder, string name, float length, float width, Vector2 at, float turn)
        {
            var box = UiWindowParts.Box(holder, name);
            UiWindowParts.Pin(box.rectTransform, Middle, new Vector2(length, width), at);
            box.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
            box.FillGradientMode = EFillGradient.None;
            box.SetBorderSize(0f);
            box.SetCornerRadius(width * 0.5f);
            box.EdgeSoftness = 1f / pixels;
            box.raycastTarget = false;
        }

        // From as it is to as it is when hit. Out of its button's own fading while it is lit: Play fades as it is pressed, and
        // the hit would go with it.
        private void Heat(float heat)
        {
            var fill = Color.Lerp(Fill, DownFill, heat);
            inside.FillColor = fill;
            plate.FillColor = inside.gameObject.activeSelf ? Color.Lerp(Border, DownBorder, heat) : fill;

            var ink = Color.Lerp(TextColor, DownTextColor, heat);
            face.color = ink;
            var holder = plate.transform.Find(ArrowName);
            if (holder != null)
            {
                for (int i = 0; i < holder.childCount; i++)
                    holder.GetChild(i).GetComponent<RoundedBox>().FillColor = ink;
            }

            float s = 1f + HitGrow * heat;
            plate.rectTransform.localScale = new Vector3(s, s, 1f);

            if (group.ignoreParentGroups != heat > 0f)
                group.ignoreParentGroups = heat > 0f;
        }

        private void Hit()
        {
            // Asked now, before the press does what it does: a Play that begins a round is not to be pressed a moment later.
            var button = GetComponentInParent<Selectable>();
            if (button != null && !button.IsInteractable())
                return;

            held = true;
            lit = true;
            fadeFrom = Time.unscaledTime + HitSeconds;
            Heat(1f);
        }

        private void Let()
        {
            held = false;
            fadeFrom = Mathf.Max(fadeFrom, Time.unscaledTime);
        }

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        // The key in the field, or the one the UiHotkey beside it binds. Looked up rather than cached: a game is
        // free to change which key a control answers to, and this is asked only when something changed.
        private KeyCode Bound()
        {
            if (key != KeyCode.None)
                return key;

            var owner = GetComponentInParent<UiHotkey>();
            return owner != null ? owner.Key : KeyCode.None;
        }

        private void Listen(bool on)
        {
            if (on && !listening)
            {
                Hotkeys.OnChanged += Refresh;
                Hotkeys.OnPressed += HandlePressed;
                listening = true;
            }
            else if (!on && listening)
            {
                Hotkeys.OnChanged -= Refresh;
                Hotkeys.OnPressed -= HandlePressed;
                listening = false;
            }
        }

        // Only the key this badge is for. Every mark in the game hears every press, so the ones that are not
        // interested say so cheaply.
        private void HandlePressed(Hotkey hotkey, bool down)
        {
            if (!built || hotkey == null || (followed != null ? hotkey != followed : hotkey.Key != Bound()))
                return;

            if (!plate.gameObject.activeSelf)
                return;

            if (down)
                Hit();
            else if (held)
                Let();
        }
    }
}
