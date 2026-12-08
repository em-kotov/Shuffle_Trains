using ShuffleCats.Sorting;
using UnityEngine;

namespace ShuffleCats.Utility
{
    public static class ColorHelper
    {
        public static Color GetColor(CatColor color) => CatColorCatalog.Default.Find(color)?.Tint ?? Color.white;

        public static Color GetGizmoColor(CatColor color) =>
            CatColorCatalog.Default.Find(color)?.GizmoTint ?? Color.black;
    }
}
