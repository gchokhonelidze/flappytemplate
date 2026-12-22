using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // One shared atlas for the Classic keys. Each cell has room for the soft shadow
    // outside the key, so the hit area and the visible diameter stay independent.
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SlotClassicIcon : MaskableGraphic
    {
        internal enum Kind { Spin, Auto, Less, More, Menu, Close, Plate, Stop, Play }

        private static bool HasPlate(Kind shape) => shape == Kind.Spin || shape == Kind.Stop || shape == Kind.Play;

        [SerializeField] private Kind kind;
        private static Texture2D atlas;

        public override Texture mainTexture
        {
            get
            {
                if (atlas == null)
                    atlas = Resources.Load<Texture2D>("SlotClassic/ClassicKeys");
                return atlas;
            }
        }

        internal static void Draw(Button key, Kind shape, float span, Color ink, float offset = 0f)
        {
            var rect = UiWindowParts.Rect(key.transform, "Classic Icon");
            // RequireComponent covers newly added icons. Older saved instances need repair too.
            UiSlotParts.Need<CanvasRenderer>(rect.gameObject);
            var icon = UiSlotParts.Need<SlotClassicIcon>(rect.gameObject);
            // The menu has a transparent face. Let the visible icon route clicks to its
            // parent Button even when Unity culls that face. Keep the full area on press.
            icon.raycastTarget = shape == Kind.Menu;
            if (icon.raycastTarget)
            {
                var area = ((RectTransform)key.transform).rect.size / (1f - SlotClassicButton.PressShrink);
                var padding = (Vector2.one * span - area) * .5f;
                icon.raycastPadding = new Vector4(padding.x, padding.y, padding.x, padding.y);
            }
            icon.color = ink;
            icon.kind = shape;
            rect.gameObject.SetActive(true);
            if (HasPlate(shape) && rect.GetSiblingIndex() != 0)
                rect.SetAsFirstSibling();
            UiWindowParts.Pin(rect, Vector2.one * 0.5f, Vector2.one * span, new Vector2(0f, offset));
            icon.SetVerticesDirty();
            Hide(key, "Glyph");
            Hide(key, "Picture");
        }

        internal static void Hide(Button key, string name = "Classic Icon")
        {
            var part = key.transform.Find(name);
            if (part != null && part.gameObject.activeSelf)
                part.gameObject.SetActive(false);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (HasPlate(kind))
            {
                var parent = (RectTransform)transform.parent;
                Quad(mesh, Kind.Plate, rect.center - rectTransform.anchoredPosition, parent.rect.width);
            }
            Quad(mesh, kind, rect.center, Mathf.Min(rect.width, rect.height));
        }

        private void Quad(VertexHelper mesh, Kind cell, Vector2 center, float diameter)
        {
            // The two large cells below the small keys keep the spin symbol and rim sharp.
            bool large = cell == Kind.Spin || cell == Kind.Plate;
            int slot = cell == Kind.Stop ? 5 : cell == Kind.Play ? 6 : (int)cell - 1;
            float span = large ? .5f : .25f;
            float half = diameter * (large ? 128f / 160f : 64f / 88f);
            float u = large ? (cell == Kind.Spin ? 0f : .5f) : slot % 4 * span;
            float v = large ? 0f : .75f - slot / 4 * span;
            // The rim and its shadow stay neutral when the player changes the symbol colour.
            Color32 tint = cell == Kind.Plate ? Color.white : color;
            int first = mesh.currentVertCount;
            mesh.AddVert(center + new Vector2(-half, -half), tint, new Vector2(u, v));
            mesh.AddVert(center + new Vector2(-half, half), tint, new Vector2(u, v + span));
            mesh.AddVert(center + new Vector2(half, half), tint, new Vector2(u + span, v + span));
            mesh.AddVert(center + new Vector2(half, -half), tint, new Vector2(u + span, v));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
