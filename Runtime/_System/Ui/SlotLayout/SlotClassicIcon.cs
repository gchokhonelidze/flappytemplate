using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // Vector icons in the same 48-unit square at every canvas scale.
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SlotClassicIcon : MaskableGraphic
    {
        internal enum Kind { Spin, Auto, Less, More }

        [SerializeField] private Kind kind;

        internal static void Draw(Button key, Kind shape, float span, Color ink, float offset = 0f)
        {
            var rect = UiWindowParts.Rect(key.transform, "Classic Icon");
            // RequireComponent covers newly added icons. Older saved instances need repair too.
            UiSlotParts.Need<CanvasRenderer>(rect.gameObject);
            var icon = UiSlotParts.Need<SlotClassicIcon>(rect.gameObject);
            icon.raycastTarget = false;
            icon.color = ink;
            icon.kind = shape;
            icon.SetVerticesDirty();
            rect.gameObject.SetActive(true);
            UiWindowParts.Pin(rect, Vector2.one * 0.5f, Vector2.one * span, new Vector2(0f, offset));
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
            float unit = Mathf.Min(rect.width, rect.height) / 48f;
            void Vertex(Vector2 point) => mesh.AddVert(rect.center + point * unit, color, Vector2.zero);
            void Triangle(Vector2 a, Vector2 b, Vector2 c)
            {
                int i = mesh.currentVertCount;
                Vertex(a);
                Vertex(b);
                Vertex(c);
                mesh.AddTriangle(i, i + 1, i + 2);
            }
            void Arc(float start, float sweep, float radius, float thickness)
            {
                int steps = Mathf.CeilToInt(sweep / 6f);
                for (int j = 0; j <= steps; j++)
                {
                    float angle = (start + sweep * j / steps) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    int i = mesh.currentVertCount;
                    Vertex(direction * radius);
                    Vertex(direction * (radius - thickness));
                    if (j == 0)
                        continue;
                    mesh.AddTriangle(i - 2, i - 1, i);
                    mesh.AddTriangle(i, i - 1, i + 1);
                }
            }

            if (kind == Kind.Spin)
            {
                Arc(43, 303, 20.5f, 7f);
                Triangle(new Vector2(18, 20), new Vector2(18, 3), new Vector2(1, 3));
            }
            else if (kind == Kind.Auto)
            {
                Arc(40, 128, 20, 4);
                Arc(220, 128, 20, 4);
                Triangle(new Vector2(17, 20), new Vector2(17, 7), new Vector2(4, 7));
                Triangle(new Vector2(-17, -20), new Vector2(-17, -7), new Vector2(-4, -7));
                Triangle(new Vector2(-5, 9), new Vector2(8, 0), new Vector2(-5, -9));
            }
            else
            {
                Arc(0, 360, 23, 2.4f);
                void Stroke(Vector2 end, Vector2 side)
                {
                    Triangle(-end + side, end + side, end - side);
                    Triangle(end - side, -end - side, -end + side);
                }
                Stroke(Vector2.right * 11, Vector2.up * 1.8f);
                if (kind == Kind.More)
                    Stroke(Vector2.up * 11, Vector2.left * 1.8f);
            }
        }
    }
}
