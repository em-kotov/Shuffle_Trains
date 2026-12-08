using UnityEngine;

namespace ShuffleCats.UI.UIHandlers
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LanguageCardGraphic : UnityEngine.UI.MaskableGraphic
    {
        [field: SerializeField]
        public float Radius { get; set; } = 8;

        [field: SerializeField]
        public float BorderWidth { get; set; } = 1.5f;

        [field: SerializeField]
        public Color BorderColor { get; set; } = new Color32(190, 162, 122, 255);

        public static void AddShadow(RectTransform rect)
        {
            var shadow = rect.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color32(108, 78, 48, 70);
            shadow.effectDistance = new Vector2(0, -3);
        }

        public static LanguageCardGraphic CreateWindowBackground(RectTransform parent, bool shadow = false)
        {
            const int cornerRadius = 20;
            const float borderWidth = 2.5f;

            if (parent == null)
                return null;

            var source = parent.GetComponent<UnityEngine.UI.Image>();

            if (source != null)
                source.enabled = false;

            var rect = parent.Find("RoundedCard") as RectTransform;

            if (rect == null)
            {
                rect = new GameObject("RoundedCard", typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.SetAsFirstSibling();
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var card = rect.GetComponent<LanguageCardGraphic>();

            if (card == null)
                card = rect.gameObject.AddComponent<LanguageCardGraphic>();

            if (shadow)
            {
                card.color = new Color32(72, 52, 36, 75);
            }
            else
            {
                card.color = new Color32(252, 242, 220, 255);
            }

            card.Radius = cornerRadius;
            card.BorderWidth = borderWidth;

            if (shadow)
            {
                card.BorderColor = card.color;
            }
            else
            {
                card.BorderColor = new Color32(187, 157, 119, 255);
            }

            card.raycastTarget = false;
            card.SetVerticesDirty();
            return card;
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();

            if (BorderWidth <= 0)
            {
                DrawRoundedRect(vh, rect, Radius, color);
                return;
            }

            DrawRoundedRect(vh, rect, Radius, BorderColor);
            rect.xMin += BorderWidth;
            rect.yMin += BorderWidth;
            rect.xMax -= BorderWidth;
            rect.yMax -= BorderWidth;
            DrawRoundedRect(vh, rect, Mathf.Max(0, Radius - BorderWidth), color);
        }

        private static void DrawRoundedRect(UnityEngine.UI.VertexHelper mesh, Rect rect, float radius, Color tint)
        {
            radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            int first = mesh.currentVertCount;
            mesh.AddVert(rect.center, tint, Vector2.zero);
            const int segments = 10;

            for (int corner = 0; corner < 4; corner++)
            {
                float centerX;

                if (corner == 0 || corner == 3)
                {
                    centerX = rect.xMax - radius;
                }
                else
                {
                    centerX = rect.xMin + radius;
                }

                float centerY;

                if (corner < 2)
                {
                    centerY = rect.yMax - radius;
                }
                else
                {
                    centerY = rect.yMin + radius;
                }

                Vector2 center = new Vector2(centerX, centerY);

                for (int i = 0; i <= segments; i++)
                {
                    float angle = ((corner * 90) + (i * 90f / segments)) * Mathf.Deg2Rad;
                    mesh.AddVert(
                        center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius),
                        tint,
                        Vector2.zero);
                }
            }

            int count = 4 * (segments + 1);

            for (int i = 0; i < count; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + ((i + 1) % count));
        }
    }
}
