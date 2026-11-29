using System.Collections.Generic;
using UnityEngine;

namespace ShuffleCats.UI.UIHandlers
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialSpotlightGraphic : UnityEngine.UI.MaskableGraphic
    {
        private const float Radius = 16;
        private static readonly Color Shade = new Color32(20, 24, 37, 190);
        private static readonly Color Rim = new Color32(255, 221, 120, 255);
        private readonly List<Rect> Holes = new ();
        private readonly List<float> Columns = new ();
        private readonly List<Rect> Bands = new ();

        public static bool Contains(Rect hole, Vector2 point)
        {
            if (hole.Contains(point) == false)
                return false;

            float radius = Mathf.Min(Radius, Mathf.Min(hole.width, hole.height) * 0.5f);
            Vector2 nearest = new Vector2(
                Mathf.Clamp(point.x, hole.xMin + radius, hole.xMax - radius),
                Mathf.Clamp(point.y, hole.yMin + radius, hole.yMax - radius));
            return (point - nearest).sqrMagnitude <= radius * radius;
        }

        public void SetHoles(IReadOnlyList<Rect> holes)
        {
            Holes.Clear();

            for (int i = 0; i < holes.Count; i++)
                Holes.Add(holes[i]);

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();

            if (Holes.Count == 0)
                return;

            Rect all = rectTransform.rect;
            Columns.Clear();
            Columns.Add(all.xMin);
            Columns.Add(all.xMax);

            foreach (Rect hole in Holes)
            {
                Columns.Add(Mathf.Clamp(hole.xMin, all.xMin, all.xMax));
                Columns.Add(Mathf.Clamp(hole.xMax, all.xMin, all.xMax));
            }

            Columns.Sort();

            for (int i = 1; i < Columns.Count; i++)
            {
                float left = Columns[i - 1], right = Columns[i];

                if (right <= left)
                    continue;

                float middle = (left + right) * 0.5f;
                Bands.Clear();

                foreach (Rect hole in Holes)
                {
                    if (middle > hole.xMin && middle < hole.xMax)
                        Bands.Add(hole);
                }

                Bands.Sort((a, b) => a.yMin.CompareTo(b.yMin));
                float bottom = all.yMin;

                foreach (Rect hole in Bands)
                {
                    DrawQuad(mesh, Rect.MinMaxRect(left, bottom, right, Mathf.Clamp(hole.yMin, all.yMin, all.yMax)));
                    bottom = Mathf.Max(bottom, Mathf.Min(hole.yMax, all.yMax));
                }

                DrawQuad(mesh, Rect.MinMaxRect(left, bottom, right, all.yMax));
            }

            foreach (Rect hole in Holes)
                DrawHole(mesh, hole, false);

            foreach (Rect hole in Holes)
                DrawHole(mesh, hole, true);
        }

        private static void DrawHole(UnityEngine.UI.VertexHelper mesh, Rect hole, bool drawRim)
        {
            const float rimWidth = 2.5f;

            float radius = Mathf.Min(Radius, Mathf.Min(hole.width, hole.height) * 0.5f);
            const int segments = 10;
            Vector2 firstInner = default, firstOuter = default, previousInner = default, previousOuter = default;

            for (int corner = 0; corner < 4; corner++)
            {
                float signX;

                if (corner == 0 || corner == 3)
                {
                    signX = 1;
                }
                else
                {
                    signX = -1;
                }

                float signY;

                if (corner < 2)
                {
                    signY = 1;
                }
                else
                {
                    signY = -1;
                }

                Vector2 sign = new Vector2(signX, signY);
                Vector2 tip = hole.center + Vector2.Scale(hole.size * 0.5f, sign);
                Vector2 center = tip - (sign * radius);

                for (int i = 0; i <= segments; i++)
                {
                    float angle = ((corner * 90) + (i * 90f / segments)) * Mathf.Deg2Rad;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 inner = center + (direction * radius);
                    Vector2 outer = center + (direction * (radius + rimWidth));

                    if (drawRim == false)
                    {
                        if (i > 0)
                            DrawTriangle(mesh, tip, previousInner, inner, Shade);
                    }
                    else if (corner != 0 || i != 0)
                    {
                        DrawStrip(mesh, previousInner, previousOuter, inner, outer);
                    }
                    else
                    {
                        firstInner = inner;
                        firstOuter = outer;
                    }

                    previousInner = inner;
                    previousOuter = outer;
                }
            }

            if (drawRim)
                DrawStrip(mesh, previousInner, previousOuter, firstInner, firstOuter);
        }

        private static void DrawQuad(UnityEngine.UI.VertexHelper mesh, Rect r)
        {
            if (r.width <= 0 || r.height <= 0)
                return;

            DrawTriangle(mesh, r.min, new Vector2(r.xMin, r.yMax), r.max, Shade);
            DrawTriangle(mesh, r.min, r.max, new Vector2(r.xMax, r.yMin), Shade);
        }

        private static void DrawStrip(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            DrawTriangle(mesh, a, b, d, Rim);
            DrawTriangle(mesh, a, d, c, Rim);
        }

        private static void DrawTriangle(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
