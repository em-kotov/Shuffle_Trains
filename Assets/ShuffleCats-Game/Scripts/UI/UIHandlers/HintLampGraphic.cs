using UnityEngine;

namespace ShuffleCats.UI.UIHandlers
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HintLampGraphic : UnityEngine.UI.MaskableGraphic
    {
        public static readonly Color DisabledTint = new Color(0.75f, 0.75f, 0.75f, 0.45f);
        private Material _lampMaterial;

        protected override void Awake()
        {
            base.Awake();
            Shader shader = Resources.Load<Shader>("HintLamp");

            if (shader != null)
            {
                _lampMaterial = new Material(shader) { name = "Hint lamp composite" };
                material = _lampMaterial;
            }
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            vh.AddVert(new Vector2(rect.xMin, rect.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(rect.xMin, rect.yMax), color, Vector2.up);
            vh.AddVert(new Vector2(rect.xMax, rect.yMax), color, Vector2.one);
            vh.AddVert(new Vector2(rect.xMax, rect.yMin), color, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        protected override void OnDestroy()
        {
            if (_lampMaterial != null)
                Destroy(_lampMaterial);

            base.OnDestroy();
        }
    }
}
