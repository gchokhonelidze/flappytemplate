using UnityEngine;
using UnityEngine.UI;

namespace FlappyTemplate
{
    // Outside the panel only. Sharing its mesh keeps the shadow out of the layout
    // and the hit test, even when the panel changes height or scrolls.
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class SlotClassicShadow : BaseMeshEffect
    {
        internal static void Set(RoundedBox box, bool show)
        {
            var shadow = box.GetComponent<SlotClassicShadow>();
            if (show && shadow == null)
                shadow = box.gameObject.AddComponent<SlotClassicShadow>();
            if (shadow != null)
                shadow.enabled = show;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || !(graphic is RoundedBox box) || mesh.currentVertCount == 0)
                return;

            var rect = box.rectTransform.rect;
            float radius = Mathf.Min(box.RadiusTopLeft, Mathf.Min(rect.width, rect.height) * .5f);
            const int steps = 10;
            const int count = 4 * (steps + 1);
            int start = mesh.currentVertCount;
            void Ring(float distance, float drop, Color32 tint)
            {
                int first = mesh.currentVertCount;
                for (int corner = 0; corner < 4; corner++)
                {
                    var center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                        corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                    center.y -= drop;
                    for (int step = 0; step <= steps; step++)
                    {
                        float angle = (corner + (float)step / steps) * Mathf.PI * .5f;
                        var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        mesh.AddVert(center + normal * (radius + distance), tint, Vector2.zero);
                    }
                }
                if (first == start)
                    return;
                for (int i = 0; i < count; i++)
                {
                    int a = first + i, b = first + (i + 1) % count;
                    mesh.AddTriangle(a - count, b - count, a);
                    mesh.AddTriangle(a, b - count, b);
                }
            }

            Ring(0f, 0f, new Color32(0, 0, 0, 145));
            Ring(7f, 3f, new Color32(0, 0, 0, 77));
            Ring(18f, 8f, new Color32(0, 0, 0, 33));
            Ring(34f, 12f, new Color32(0, 0, 0, 0));
        }
    }
}
