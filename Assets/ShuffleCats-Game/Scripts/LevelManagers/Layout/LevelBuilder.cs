using System.Collections.Generic;
using UnityEngine;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.Sorting;

namespace ShuffleCats.LevelManagers.Layout
{
    public class LevelBuilder : MonoBehaviour
    {
        [Header("Spawn Parent (optional)")]
        [SerializeField] private Transform _catsParent;

        public List<Subscriber> BuildCats(LevelConfig gridConfig, IReadOnlyList<CatPlacement> cats)
        {
            List<Subscriber> result = new ();
            Transform catsParent = _catsParent != null ? _catsParent : transform;

            if (gridConfig == null || cats == null)
            {
                Debug.LogError("LevelBuilder requires a grid configuration and a list of cat placements.", this);
                return result;
            }

            CatColorCatalog catalog = CatColorCatalog.Default;
            for (int i = 0; i < cats.Count; i++)
            {
                CatPlacement placement = cats[i];
                if (placement == null)
                {
                    Debug.LogError($"LevelBuilder - empty cat placement at index {i}.", this);
                    continue;
                }

                Subscriber prefab = catalog.Find(placement.Color)?.GetPrefab(placement.Length);

                if (prefab == null)
                {
                    Debug.LogError($"LevelBuilder - missing cat prefab for color " +
                                $"{placement.Color} length {placement.Length}");
                    continue;
                }

                Vector3 worldPosition = gridConfig.ConvertCellToWorld(placement.Cell);
                Subscriber cat = Instantiate(prefab, worldPosition, Quaternion.Euler(placement.EulerAngles));
                cat.transform.SetParent(catsParent, worldPositionStays: true);
                cat.Configure(
                    placement.Orientation,
                    placement.SignDirection,
                    placement.InvertFlip,
                    placement.TrackFlipSeparate,
                    placement.InvertFlipTrack,
                    placement.ApplyRotationFix,
                    placement.RotateFixLeft,
                    placement.Passengers);
                result.Add(cat);
            }

            return result;
        }
    }
}
