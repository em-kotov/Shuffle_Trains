using ShuffleCats.Utility;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace ShuffleCats.Tracks
{
    public class TrackRegistrator : MonoBehaviour
    {
        [SerializeField] private SplineContainer _gizmoTrack;

        private SplineContainer _track;
        private Counter _counter;

        public int CurrentCount => _counter.CurrentCount;

        public int MaxCount => _counter.MaxCount;

        public void Initialize(
            SplineContainer track,
            Counter counter,
            int maxCarsCount)
        {
            _track = track;
            _counter = counter;

            _counter.Initialize(maxCarsCount);
            _counter.ShowCurrent();
        }

        public bool HasAvailableSlot()
        {
            return _counter.CurrentCount < _counter.MaxCount;
        }

        public void Reserve()
        {
            _counter.Add();
            _counter.ShowCurrent();
        }

        public void Unregister()
        {
            _counter.Remove();
            _counter.ShowCurrent();
        }

        public Vector3 GetEntryPoint(
            Vector3 position,
            float searchMin,
            float searchMax,
            out float interpolatedSplinePosition)
        {
            Vector3 localPosition = _track.transform.InverseTransformPoint(position);

            float3 nearest = SplineUtilityExtension.GetNearestPoint(
                _track.Spline,
                localPosition,
                out interpolatedSplinePosition,
                searchMin,
                searchMax);

            return _track.transform.TransformPoint(nearest);
        }

        private void OnDrawGizmos()
        {
            const float sampleGizmoRadius = 0.1f;

            const int segmentCount = 46;

            if (_gizmoTrack == null)
                return;

            float trackLength = _gizmoTrack.Spline.GetLength();
            float segmentLength = trackLength / segmentCount;

            Gizmos.color = Color.red;

            for (int i = 0; i <= segmentCount; i++)
            {
                float distance = segmentLength * i;

                float t = distance / trackLength;
                Vector3 localPosition = _gizmoTrack.Spline.EvaluatePosition(t);
                Vector3 worldPosition = _gizmoTrack.transform.TransformPoint(localPosition);

                Gizmos.DrawSphere(worldPosition, sampleGizmoRadius);
            }
        }
    }
}
