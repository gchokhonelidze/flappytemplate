using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // A wave round a control when it is pressed: a ring that starts on the control's own outline, runs outwards
    // and fades, with a soft glow inside it, while the control itself dips a little and springs back. The thing
    // a player's finger is on answers before anything else does.
    //
    //     UiRipple.On(button.gameObject);                       // waves round the button on every press
    //     UiRipple.On(slider.gameObject, handle).Play();        // round the handle, once, now
    //
    // The ring is the control's own shape grown outwards - a pill stays a pill, a circle a circle - and is drawn
    // over whatever is beside the control, as the last of its siblings, so a neighbour does not cut it off. Ring
    // and glow are both hollow: they begin at the control's outline and nothing of them is across its face. A
    // sibling inside a grid or a layout group is taken out of its hands, the same way a window's close button
    // is, so nothing around the control moves.
    //
    // Nor does a mask cut it off, as long as the control itself is all inside that mask; one scrolled half out
    // of sight keeps its wave inside with it. And near the edge of the screen it runs only as far as there is.
    //
    // Play On Press is the usual case. A switch turns it off and calls Play from whatever flips it - a press, a
    // hotkey, a setting arriving from another tab - and passes the colour of the state it flipped to.
    [AddComponentMenu("UI/Ripple")]
    [DisallowMultipleComponent]
    public class UiRipple : MonoBehaviour, IPointerDownHandler
    {
        private const string RingName = "Ripple";

        [Tooltip("What the wave runs round. Empty is this object.")]
        [SerializeField]
        private RectTransform target;

        [Tooltip("Start a wave whenever this object is pressed. Off leaves it to Play, for a control that should answer to what it did rather than to the press.")]
        [SerializeField]
        private bool playOnPress = true;

        [Tooltip("The ring, and the glow inside it. Its alpha is where the wave starts; it fades from there to nothing.")]
        [SerializeField]
        private Color color = new Color(1f, 1f, 1f, 0.55f);

        [Tooltip("How far past the control's edge the wave runs before it is gone.")]
        [Min(0f)]
        [SerializeField]
        private float spread = 14f;

        [Tooltip("Seconds from the press to the last ring fading out.")]
        [Min(0.05f)]
        [SerializeField]
        private float duration = 0.6f;

        [Tooltip("Width of the ring as it sets off. It thins as it travels.")]
        [Min(0.5f)]
        [SerializeField]
        private float thickness = 3f;

        [Tooltip("The soft fill inside the ring, as a share of the ring's own alpha. Nought leaves a bare ring.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float glow = 0.35f;

        [Tooltip("Rings per wave, each setting off a little after the one before.")]
        [Range(1, 3)]
        [SerializeField]
        private int rings = 2;

        [Tooltip("Seconds between one ring of a wave and the next.")]
        [Min(0f)]
        [SerializeField]
        private float stagger = 0.12f;

        [Tooltip("How far the control dips on a press, as a share of its size. Nought keeps it still.")]
        [Range(0f, 0.3f)]
        [SerializeField]
        private float punch = 0.06f;

        // A ring in flight: the box that draws it, when it set off, and its colour - which is per wave, so a
        // switch can send a green one on and a grey one off without the two repainting each other.
        private struct Wave
        {
            public RoundedBox Box;
            public RoundedBox Glow;
            public float Start;
            public float Spread;
            public Color Color;
        }

        private const string GlowName = "Glow";

        // What is left of a wave where the screen ends right beside the control.
        private const float LeastSpread = 3f;

        private static readonly Vector3[] corners = new Vector3[4];

        // Not serialized: rings are made at runtime and only live as long as the scene does. A scene saved from
        // play mode has nothing of this in it.
        private readonly List<Wave> waves = new List<Wave>();
        private readonly List<RoundedBox> idle = new List<RoundedBox>();

        private Vector3 restScale = Vector3.one;
        private float punchStart = -1f;

        /// <summary>What the wave runs round. Null is this object.</summary>
        public RectTransform Target
        {
            get => target != null ? target : transform as RectTransform;
            set => target = value;
        }

        public bool PlayOnPress
        {
            get => playOnPress;
            set => playOnPress = value;
        }

        public Color Color
        {
            get => color;
            set => color = value;
        }

        public float Spread
        {
            get => spread;
            set => spread = Mathf.Max(0f, value);
        }

        public float Duration
        {
            get => duration;
            set => duration = Mathf.Max(0.05f, value);
        }

        public float Punch
        {
            get => punch;
            set => punch = Mathf.Clamp(value, 0f, 0.3f);
        }

        /// <summary>Puts a ripple on an object, or hands back the one already there. A target, when given, is
        /// what the wave runs round in place of the object itself.</summary>
        public static UiRipple On(GameObject host, RectTransform around = null)
        {
            if (host == null)
                return null;

            var ripple = host.GetComponent<UiRipple>();
            if (ripple == null)
                ripple = host.AddComponent<UiRipple>();

            if (around != null)
                ripple.target = around;

            return ripple;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!playOnPress || eventData.button != PointerEventData.InputButton.Left)
                return;

            // A control that cannot be used does not answer: a wave off a greyed-out button would say the press
            // did something.
            var selectable = GetComponent<Selectable>();
            if (selectable != null && !selectable.IsInteractable())
                return;

            Play();
        }

        /// <summary>Sends a wave out in this ripple's own colour.</summary>
        public void Play() => Play(color);

        /// <summary>Sends a wave out in a colour of its own - a switch's on colour, say. The alpha is where
        /// it starts.</summary>
        public void Play(Color tint)
        {
            // Rings are scene objects, so none are made outside play mode: a switch flipped from an editor
            // script would otherwise leave them saved into the scene.
            if (!Application.isPlaying || !isActiveAndEnabled)
                return;

            var around = Target;
            if (around == null || around.parent == null)
                return;

            float now = Time.unscaledTime;
            float reach = Reach(around);
            bool free = Free(around);

            for (int i = 0; i < Mathf.Clamp(rings, 1, 3); i++)
            {
                var box = Take(around);
                if (box == null)
                    return;

                var inner = box.transform.GetChild(0).GetComponent<RoundedBox>();
                box.maskable = !free;
                inner.maskable = !free;

                waves.Add(new Wave { Box = box, Glow = inner, Start = now + i * stagger, Spread = reach, Color = tint });
                Draw(waves[waves.Count - 1], now);
            }

            if (punch > 0f)
            {
                // The size it rests at is taken only while it is resting, so a second press mid-dip springs
                // back to the real size rather than to the dip.
                if (punchStart < 0f)
                    restScale = around.localScale;

                punchStart = now;
            }
        }

        /// <summary>Stops every wave and puts the control back at its own size.</summary>
        public void Stop()
        {
            for (int i = 0; i < waves.Count; i++)
                Park(waves[i].Box);

            waves.Clear();

            if (punchStart >= 0f && Target != null)
                Target.localScale = restScale;

            punchStart = -1f;
        }

        void OnDisable()
        {
            Stop();
        }

        void OnDestroy()
        {
            Stop();

            // The rings are siblings rather than children, so they do not go with this object on their own.
            for (int i = 0; i < idle.Count; i++)
            {
                if (idle[i] != null)
                    Destroy(idle[i].gameObject);
            }

            idle.Clear();
        }

        void LateUpdate()
        {
            float now = Time.unscaledTime;

            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var wave = waves[i];

                if (wave.Box == null || now - wave.Start >= duration)
                {
                    Park(wave.Box);
                    waves.RemoveAt(i);
                    continue;
                }

                Draw(wave, now);
            }

            if (punchStart < 0f)
                return;

            var around = Target;
            if (around == null)
            {
                punchStart = -1f;
                return;
            }

            // In and out over the first half of the wave: a quick dip that is over by the time the ring is
            // properly on its way, so the control is back where the eye left it.
            float half = Mathf.Max(0.05f, duration * 0.45f);
            float u = (now - punchStart) / half;

            if (u >= 1f)
            {
                around.localScale = restScale;
                punchStart = -1f;
                return;
            }

            around.localScale = restScale * (1f - punch * Mathf.Sin(Mathf.PI * u));
        }

        // One frame of one ring. It eases out - fast off the edge, slowing as it fades - since a ring that ran at
        // an even pace would read as something sliding rather than as a wave spending itself.
        private void Draw(Wave wave, float now)
        {
            var box = wave.Box;
            var around = Target;
            if (box == null || around == null)
                return;

            float t = Mathf.Clamp01((now - wave.Start) / duration);

            // Not started yet: a staggered ring waits, invisible, at the edge.
            bool waiting = now < wave.Start;

            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float fade = waiting ? 0f : Mathf.Pow(1f - t, 2f);

            // All of it outside the control's outline, and none of it past the reach.
            float line = Mathf.Min(Mathf.Lerp(thickness, thickness * 0.25f, ease), wave.Spread);
            float grow = line + (wave.Spread - line) * ease;

            // Measured off the rest size, not the dipping one, so the ring does not shrink with the punch.
            var size = Vector2.Scale(around.rect.size, Abs(punchStart >= 0f ? restScale : around.localScale));
            float radius = Mathf.Min(Radius(around), Mathf.Min(size.x, size.y) * 0.5f);

            var rect = box.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size + Vector2.one * (grow * 2f);
            rect.position = around.TransformPoint(around.rect.center);
            rect.localRotation = around.localRotation;

            var ring = wave.Color;
            ring.a *= fade;

            var fill = wave.Color;
            fill.a *= fade * glow * (1f - ease);

            Hollow(box, radius + grow, line, ring);

            if (wave.Glow != null)
                Hollow(wave.Glow, radius + grow, grow, fill);
        }

        private static void Hollow(RoundedBox box, float radius, float width, Color tint)
        {
            box.FillColor = new Color(tint.r, tint.g, tint.b, 0f);
            box.SetCornerRadius(radius);
            box.SetBorderSize(width);
            box.SetBorderColor(tint);
        }

        // As far as it runs: the spread, or as much of it as there is before the edge of the screen on the side that is
        // nearest. One cut off along one side reads as broken, and a smaller one reads as a smaller one.
        private float Reach(RectTransform around)
        {
            var canvas = around.GetComponentInParent<Canvas>();
            var top = canvas != null ? canvas.rootCanvas : null;
            if (top == null)
                return spread;

            var screen = (RectTransform)top.transform;
            var bounds = screen.rect;
            around.GetWorldCorners(corners);

            float room = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = screen.InverseTransformPoint(corners[i]);
                room = Mathf.Min(room, at.x - bounds.xMin, bounds.xMax - at.x);
                room = Mathf.Min(room, at.y - bounds.yMin, bounds.yMax - at.y);
            }

            // In the units the ring is drawn in, which a page or a window may have scaled.
            float unit = screen.lossyScale.x > 0f ? Mathf.Abs(around.parent.lossyScale.x / screen.lossyScale.x) : 1f;
            return unit > 0f ? Mathf.Clamp(room / unit, Mathf.Min(LeastSpread, spread), spread) : spread;
        }

        // Whether the control is all inside whatever clips it, and the wave may run out over the edge of that.
        private static bool Free(RectTransform around)
        {
            around.GetWorldCorners(corners);

            for (var at = around.parent; at != null; at = at.parent)
            {
                var rect = at.GetComponent<RectMask2D>();
                var mask = at.GetComponent<Mask>();
                if ((rect == null || !rect.isActiveAndEnabled) && (mask == null || !mask.isActiveAndEnabled))
                    continue;

                var clip = ((RectTransform)at).rect;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 corner = at.InverseTransformPoint(corners[i]);
                    if (corner.x < clip.xMin - 0.5f || corner.x > clip.xMax + 0.5f || corner.y < clip.yMin - 0.5f || corner.y > clip.yMax + 0.5f)
                        return false;
                }
            }

            return true;
        }

        // A ring that is not in use, or a new one. Placed over the target's siblings every time, since what is
        // around it may have been reordered since the last wave.
        private RoundedBox Take(RectTransform around)
        {
            RoundedBox box = null;

            while (idle.Count > 0 && box == null)
            {
                box = idle[idle.Count - 1];
                idle.RemoveAt(idle.Count - 1);
            }

            if (box == null)
            {
                var made = new GameObject(RingName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedBox), typeof(LayoutElement));

                // Out of the layout's hands: a grid or a layout group would otherwise place the ring as one more
                // cell, and everything beside the control would jump on every press.
                made.GetComponent<LayoutElement>().ignoreLayout = true;

                box = made.GetComponent<RoundedBox>();
                box.FillGradientMode = EFillGradient.None;
                box.EdgeSoftness = 1.25f;
                box.raycastTarget = false;

                var within = new GameObject(GlowName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedBox));
                var glowRect = (RectTransform)within.transform;
                glowRect.SetParent(box.transform, false);
                glowRect.anchorMin = Vector2.zero;
                glowRect.anchorMax = Vector2.one;
                glowRect.offsetMin = Vector2.zero;
                glowRect.offsetMax = Vector2.zero;

                var inner = within.GetComponent<RoundedBox>();
                inner.FillGradientMode = EFillGradient.None;
                inner.EdgeSoftness = 0f;
                inner.raycastTarget = false;
            }

            var rect = box.rectTransform;
            if (rect.parent != around.parent)
            {
                rect.SetParent(around.parent, false);
                rect.gameObject.layer = around.gameObject.layer;
                rect.localScale = Vector3.one;
            }

            rect.SetAsLastSibling();
            rect.GetChild(0).gameObject.layer = rect.gameObject.layer;
            box.gameObject.SetActive(true);
            return box;
        }

        private void Park(RoundedBox box)
        {
            if (box == null)
                return;

            box.gameObject.SetActive(false);
            idle.Add(box);
        }

        // The control's own corner, so the ring is its shape grown outwards. A plain graphic has square
        // corners, which is what it draws.
        private static float Radius(RectTransform around)
        {
            var box = around.GetComponent<RoundedBox>();
            if (box == null)
                return 0f;

            return Mathf.Max(Mathf.Max(box.RadiusTopLeft, box.RadiusTopRight), Mathf.Max(box.RadiusBottomLeft, box.RadiusBottomRight));
        }

        private static Vector2 Abs(Vector3 scale) => new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
    }
}
