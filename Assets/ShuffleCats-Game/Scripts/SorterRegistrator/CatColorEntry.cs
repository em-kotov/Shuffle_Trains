using System;
using ShuffleCats.Car.Subscribers;
using UnityEngine;

namespace ShuffleCats.Sorting
{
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
