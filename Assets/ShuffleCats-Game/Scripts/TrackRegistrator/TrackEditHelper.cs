using UnityEngine;
using UnityEngine.Splines;

namespace ShuffleCats.Tracks
{
    public class TrackEditHelper : MonoBehaviour
    {
        [Tooltip("Change to match gizmo cube (1 segment) with car wagon (for finding car length)")]
        [SerializeField] private float _segmentsCount = 53f;
        [SerializeField] private SplineContainer _track;

        private float _segmentLength;
        private float _carLength = 0f;
        private float _trackLength;
        private Vector3 _size;
        private Color _color = Color.blue;

        private void OnDrawGizmos()
        {
            if (_track == null)
                return;

            Gizmos.color = _color;

            _trackLength = _track.Spline.GetLength();
            FindCarLength();
            Gizmos.DrawWireCube(transform.position, _size);
        }

        private void FindCarLength()
        {
            _segmentLength = _trackLength / _segmentsCount;

            if (_carLength != _segmentLength)
            {
                _carLength = _segmentLength;
                _size = new (_carLength, _carLength, _carLength);
            }
        }
    }
}
