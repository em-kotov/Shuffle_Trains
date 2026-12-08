using System;
using UnityEngine;

namespace ShuffleCats.Themes
{
    [Serializable]
    public class StationThemeEntry
    {
        [SerializeField] private SpriteRenderer Target;
        [SerializeField] private ThemeApplier.StationSpriteVariant Sprite;
        [SerializeField] private bool FlipX;
        [SerializeField] private bool FlipY;

        public StationThemeEntry(
            SpriteRenderer target,
            ThemeApplier.StationSpriteVariant variant,
            bool flipX,
            bool flipY)
        {
            Target = target;
            Sprite = variant;
            FlipX = flipX;
            FlipY = flipY;
        }

        public SpriteRenderer Renderer => Target;

        public ThemeApplier.StationSpriteVariant Variant => Sprite;

        public bool IsFlippedX => FlipX;

        public bool IsFlippedY => FlipY;
    }
}
