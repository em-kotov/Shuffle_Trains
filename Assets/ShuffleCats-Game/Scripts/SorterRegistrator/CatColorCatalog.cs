using System;
using UnityEngine;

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
}
