using System;
using UnityEngine;
using ShuffleCats.Car.Subscribers;

namespace ShuffleCats.Sorting
{
    [CreateAssetMenu(fileName = "CatColorCatalog", menuName = "ShuffleCats/Cats/Color Catalog")]
    public sealed class CatColorCatalog : ScriptableObject
    {
        private const string ResourcePath = "CatColorCatalog";
        private static CatColorCatalog _default;

        [SerializeField] private CatColorEntry[] _entries;

        public static CatColorCatalog Default
        {
            get
            {
                if (_default == null)
                    _default = Resources.Load<CatColorCatalog>(ResourcePath);

                if (_default == null)
                    throw new InvalidOperationException($"Missing Resources/{ResourcePath}.");

                return _default;
            }
        }

        public CatColorEntry Find(CatColor color)
        {
            foreach (CatColorEntry entry in _entries)
            {
                if (entry != null && entry.Color == color)
                    return entry;
            }

            return null;
        }
    }

    [Serializable]
    public sealed class CatColorEntry
    {
        [SerializeField] private CatColor _color;
        [SerializeField] private Color _tint = UnityEngine.Color.white;
        [SerializeField] private Color _gizmoTint = UnityEngine.Color.black;
        [SerializeField] private bool _singleCatFacesRight;
        [SerializeField] private Subscriber _singlePrefab;
        [SerializeField] private Subscriber _doublePrefab;

        public CatColor Color => _color;
        public Color Tint => _tint;
        public Color GizmoTint => _gizmoTint;
        public bool SingleCatFacesRight => _singleCatFacesRight;

        public Subscriber GetPrefab(int length) => length switch
        {
            1 => _singlePrefab,
            2 => _doublePrefab,
            _ => null,
        };
    }
}
