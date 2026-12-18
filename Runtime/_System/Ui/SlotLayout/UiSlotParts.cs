using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlappyTemplate
{
    internal enum ESlotGlyph
    {
        Up,
        Down,
        Play,
        Menu,
        Stop,
        Cross,
    }

    // The pieces a slot layout's blocks are made of: a box wearing a face, a button, a label, a glyph. Each is found by its
    // name before it is made, the way the windows' parts are, so building again doubles nothing.
    internal static class UiSlotParts
    {
        private const string FaceName = "Face";
        private const string GlyphName = "Glyph";
        private const string PictureName = "Picture";

        public static T Need<T>(GameObject host) where T : Component
        {
            var found = host.GetComponent<T>();
            return found != null ? found : host.AddComponent<T>();
        }

        /// <summary>Places a rect by its top left corner inside its parent's top left. Written only where it differs, so a
        /// layout that has not changed marks nothing dirty.</summary>
        public static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            var corner = new Vector2(0f, 1f);
            if (rect.anchorMin != corner)
                rect.anchorMin = corner;
            if (rect.anchorMax != corner)
                rect.anchorMax = corner;
            if (rect.pivot != corner)
                rect.pivot = corner;

            var position = new Vector2(x, -y);
            if (rect.anchoredPosition != position)
                rect.anchoredPosition = position;

            var size = new Vector2(Mathf.Max(0f, width), Mathf.Max(0f, height));
            if (rect.sizeDelta != size)
                rect.sizeDelta = size;
        }

        public static void Place(Component part, float x, float y, float width, float height) =>
            Place((RectTransform)part.transform, x, y, width, height);

        public static Button Button(Transform parent, string name)
        {
            var box = UiWindowParts.Box(parent, name);
            box.raycastTarget = true;

            var button = Need<Button>(box.gameObject);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.ColorTint;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            // The whole button fades instead - see Enable - so its lettering goes with it.
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Need<CanvasGroup>(box.gameObject);
            return button;
        }

        /// <summary>What a button does. Listeners added from code are not saved with a scene, so they are put on every time the
        /// layout wakes, onto buttons that may have been saved with it.</summary>
        public static void On(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                // A pressed button stays selected, and the event system presses whatever is selected again on Enter: a
                // player who had clicked Play would bet with it.
                var events = EventSystem.current;
                if (events != null && events.currentSelectedGameObject == button.gameObject)
                    events.SetSelectedGameObject(null);

                action();
            });
        }

        /// <summary>Whether a button may be pressed, faded while it may not.</summary>
        public static void Enable(Button button, bool usable, UiSlotSkin skin, bool keepVisible = false)
        {
            if (button.interactable != usable)
                button.interactable = usable;

            var group = button.GetComponent<CanvasGroup>();
            float alpha = usable || keepVisible ? 1f : skin.DisabledAlpha;
            if (group != null && !Mathf.Approximately(group.alpha, alpha))
                group.alpha = alpha;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, float size, TextAlignmentOptions align, bool bold)
        {
            var label = UiWindowParts.Label(parent, name);
            label.alignment = align;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // Not an ellipsis: TextMeshPro's default font has none, and warns about it on every label.
            label.overflowMode = TextOverflowModes.Truncate;
            // A longer word in another language, or a longer number in another coin, shrinks rather than spilling out.
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Max(6f, size * 0.38f);
            return label;
        }

        /// <summary>Makes a well somewhere a number is typed. What is done with it is added to its onEndEdit, which comes
        /// empty.</summary>
        public static TMP_InputField Field(RoundedBox well, TMP_InputField.ContentType content)
        {
            var area = UiWindowParts.Rect(well.transform, "Text Area");
            Need<RectMask2D>(area.gameObject);

            var text = UiWindowParts.Label(area, "Text");
            text.alignment = TextAlignmentOptions.Left;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            UiWindowParts.Stretch(text.rectTransform, 0f, 0f, 0f, 0f);

            var field = Need<TMP_InputField>(well.gameObject);
            field.textViewport = area;
            field.textComponent = text;
            field.contentType = content;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.transition = Selectable.Transition.None;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.customCaretColor = true;
            field.onEndEdit.RemoveAllListeners();
            return field;
        }

        /// <summary>A switch's track or its knob: one colour, whatever the skin's art is.</summary>
        public static void Pill(RoundedBox box, Color fill, float radius)
        {
            box.FillGradientMode = EFillGradient.None;
            box.FillColor = fill;
            box.SetBorderSize(0f);
            box.SetCornerRadius(radius);
            box.EdgeSoftness = 1.25f;
        }

        public static void Ink(TextMeshProUGUI label, UiSlotSkin skin, Color color)
        {
            var font = skin.Font != null ? skin.Font : TMP_Settings.defaultFontAsset;
            if (font != null && label.font != font)
                label.font = font;
            if (label.color != color)
                label.color = color;
        }

        /// <summary>Dresses a box in a face: its colours, or its sprite with the box's own drawing cleared away.</summary>
        public static void Dress(RoundedBox box, SlotFace face)
        {
            bool sprite = face.Sprite != null;
            var picture = Picture(box, face);

            // Cleared rather than switched off under a sprite: the box is still what takes the press.
            box.FillGradientMode = EFillGradient.None;
            box.BorderGradientMode = EBorderGradient.None;
            box.FillColor = sprite ? Color.clear : face.Fill;
            box.SetBorderSize(sprite ? 0f : face.BorderSize);
            box.SetBorderColor(face.Border);
            box.SetCornerRadius(face.Radius);
            box.EdgeSoftness = face.Radius > 0f ? 1.25f : 0f;

            var button = box.GetComponent<Button>();
            if (button != null)
                button.targetGraphic = sprite ? (Graphic)picture : box;
        }

        /// <summary>Nothing but the lettering: for a button on a box that is somebody else's.</summary>
        public static SlotFace Bare(Color ink, float radius) => new SlotFace(new Color(1f, 1f, 1f, 0f), ink, radius);

        /// <summary>As round as a square can be, where it is drawn rather than a sprite.</summary>
        public static void Round(Button button, Vector2 size) =>
            button.GetComponent<RoundedBox>().SetCornerRadius(Mathf.Max(1f, Mathf.Min(size.x, size.y) * 0.5f));

        /// <summary>How wide a label's text is at a size. Auto sizing is off for the moment it takes: measured with it on, a
        /// label that has already shrunk answers with its shrunken width and never grows back.</summary>
        public static float Wide(TextMeshProUGUI label, float at)
        {
            label.enableAutoSizing = false;
            label.fontSize = at;
            float wide = label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x;
            label.enableAutoSizing = true;
            return wide;
        }

        /// <summary>The face's sprite over a box, and nothing of the box's own. Put away when the face has none.</summary>
        public static Image Picture(RoundedBox box, SlotFace face)
        {
            bool sprite = face.Sprite != null;
            var picture = UiWindowParts.Find<Image>(box.transform, FaceName);

            if (sprite && picture == null)
                picture = UiWindowParts.Picture(box.transform, FaceName);

            if (picture != null)
            {
                picture.gameObject.SetActive(sprite);
                if (sprite)
                {
                    picture.transform.SetAsFirstSibling();
                    UiWindowParts.Stretch(picture.rectTransform, 0f, 0f, 0f, 0f);
                    picture.sprite = face.Sprite;
                    picture.type = face.Sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                    picture.pixelsPerUnitMultiplier = Mathf.Max(0.05f, face.SpriteScale);
                    picture.color = face.SpriteTint;
                    picture.raycastTarget = false;
                }
            }

            return picture;
        }

        public static void Dress(Button button, SlotFace face, UiSlotSkin skin)
        {
            Dress(button.GetComponent<RoundedBox>(), face);
            SlotClassicButton.Set(button, skin.Classic);

            PressWave(button, skin.Waves, 10f);
        }

        // Prefabs and previously applied skins can already have a ripple attached.
        public static void PressWave(Button button, bool enabled, float spread = 8f)
        {
            if (!enabled)
            {
                if (button.TryGetComponent<UiRipple>(out var existing))
                    existing.enabled = false;
                return;
            }
            var wave = UiRipple.On(button.gameObject);
            wave.enabled = true;
            wave.Spread = spread;
        }

        /// <summary>Draws a glyph in the middle of a button, or puts the skin's own picture there.</summary>
        public static void Glyph(Transform button, ESlotGlyph glyph, float span, Color ink, Sprite sprite)
        {
            var picture = UiWindowParts.Find<Image>(button, PictureName);
            if (sprite != null && picture == null)
                picture = UiWindowParts.Picture(button, PictureName);

            if (picture != null)
            {
                picture.gameObject.SetActive(sprite != null);
                picture.sprite = sprite;
                picture.preserveAspect = true;
                picture.color = Color.white;
                // A picture fills its square, a drawn glyph is lighter in it, so a picture is given a little more.
                UiWindowParts.Pin(picture.rectTransform, Half, Vector2.one * span * 1.25f, Vector2.zero);
            }

            var holder = UiWindowParts.Rect(button, GlyphName);
            holder.gameObject.SetActive(sprite == null);
            UiWindowParts.Pin(holder, Half, Vector2.one * span, Vector2.zero);

            if (sprite != null)
                return;

            float stroke = span * 0.2f;
            switch (glyph)
            {
                case ESlotGlyph.Up:
                case ESlotGlyph.Down:
                    // Two strokes meeting at the point, each run on by half its own width so they meet rounded.
                    float side = glyph == ESlotGlyph.Up ? 1f : -1f;
                    float run = span * 0.66f;
                    float reach = run * 0.3535f - stroke * 0.25f;
                    Bar(holder, "A", run, stroke, new Vector2(-reach, 0f), 45f * side, ink);
                    Bar(holder, "B", run, stroke, new Vector2(reach, 0f), -45f * side, ink);
                    break;
                case ESlotGlyph.Cross:
                    Bar(holder, "A", span * 1.2f, stroke * 0.8f, Vector2.zero, 45f, ink);
                    Bar(holder, "B", span * 1.2f, stroke * 0.8f, Vector2.zero, -45f, ink);
                    Away(holder, "C");
                    break;
                case ESlotGlyph.Menu:
                    float bar = span * 0.15f;
                    Bar(holder, "A", span, bar, new Vector2(0f, span * 0.32f), 0f, ink);
                    Bar(holder, "B", span, bar, Vector2.zero, 0f, ink);
                    Bar(holder, "C", span, bar, new Vector2(0f, -span * 0.32f), 0f, ink);
                    holder.Find("C").gameObject.SetActive(true);
                    break;
                case ESlotGlyph.Stop:
                    // Play's own button is Stop's as well, so the one is put away for the other.
                    Away(holder, "A");
                    Bar(holder, "Stop", span * 0.8f, span * 0.8f, Vector2.zero, 0f, ink);
                    holder.Find("Stop").GetComponent<RoundedBox>().SetCornerRadius(span * 0.12f);
                    holder.Find("Stop").gameObject.SetActive(true);
                    break;
                default:
                    Away(holder, "Stop");
                    Triangle(holder, span, ink);
                    break;
            }
        }

        private static void Away(Transform holder, string name)
        {
            var part = holder.Find(name);
            if (part != null && part.gameObject.activeSelf)
                part.gameObject.SetActive(false);
        }

        private static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

        private static void Bar(RectTransform holder, string name, float length, float stroke, Vector2 at, float turn, Color ink)
        {
            var box = UiWindowParts.Box(holder, name);
            UiWindowParts.Pin(box.rectTransform, Half, new Vector2(length, stroke), at);
            box.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
            box.FillGradientMode = EFillGradient.None;
            box.FillColor = ink;
            box.SetBorderSize(0f);
            box.SetCornerRadius(stroke * 0.5f);
            box.EdgeSoftness = 1.25f;
            box.raycastTarget = false;
        }

        private static void Triangle(RectTransform holder, float span, Color ink)
        {
            var found = UiWindowParts.Find<UiTriangle>(holder, "A");
            if (found == null)
            {
                var created = new GameObject("A", typeof(RectTransform), typeof(CanvasRenderer), typeof(UiTriangle));
                created.layer = holder.gameObject.layer;
                created.transform.SetParent(holder, false);
                found = created.GetComponent<UiTriangle>();
            }

            if (!found.gameObject.activeSelf)
                found.gameObject.SetActive(true);

            // Drawn pointing up; turned to point right, and moved on a little since a triangle's weight is behind its middle.
            UiWindowParts.Pin(found.rectTransform, Half, new Vector2(span, span * 0.88f), new Vector2(span * 0.08f, 0f));
            found.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            found.color = ink;
            found.CornerRadius = span * 0.1f;
            found.raycastTarget = false;
        }
    }
}
