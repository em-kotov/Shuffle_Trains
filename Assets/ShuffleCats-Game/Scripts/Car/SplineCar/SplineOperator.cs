using ShuffleCats.Parking;
using ShuffleCats.Utility;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace ShuffleCats.Car.Splines
{
    public class SplineOperator : MonoBehaviour
    {
        private SplineAnimate _splineAnimate;
        private ParkingRegistrator _parkingRegistrator;
        private float _baseDuration;
        private float _speedMultiplier = 1f;
        private bool _isFollowingSpline;

        public void Initialize(SplineAnimate splineAnimate, ParkingRegistrator parkingRegistrator)
        {
            _splineAnimate = splineAnimate;
            _parkingRegistrator = parkingRegistrator;
            _isFollowingSpline = false;
        }

        public void EnableSplineAnimate(SplineContainer splineContainer, float startOffset, float speed)
        {
            _splineAnimate.enabled = true;
            _splineAnimate.Container = splineContainer;
            _splineAnimate.StartOffset = startOffset;
            ConfigureDuration(splineContainer.Spline, speed);

            _splineAnimate.NormalizedTime = 0f;
            _isFollowingSpline = true;
            _splineAnimate.Play();
        }

        public void Pause()
        {
            _splineAnimate.Pause();
        }

        public void Play()
        {
            _splineAnimate.Play();
        }

        public Vector3 PrepareSwitchToNearest(
            SplineContainer newSplineContainer,
            Vector3 worldPosition,
            float speed,
            out float targetT)
        {
            const int nearestPointResolution = 32;
            const int nearestPointIterations = 8;

            _isFollowingSpline = false;
            Vector3 localPosition = newSplineContainer.transform.InverseTransformPoint(worldPosition);
            float3 nearest = SplineUtilityExtension.GetNearestPoint(
                newSplineContainer.Spline,
                localPosition,
                out targetT,
                resolution: nearestPointResolution,
                iterations: nearestPointIterations);

            _splineAnimate.Container = newSplineContainer;
            _splineAnimate.StartOffset = 0f;
            ConfigureDuration(newSplineContainer.Spline, speed);
            return newSplineContainer.transform.TransformPoint(nearest);
        }

        public void ApplyNormalizedTime(float t)
        {
            _splineAnimate.NormalizedTime = t;
            _isFollowingSpline = true;
        }

        private void Update()
        {
            if (_isFollowingSpline == false)
                return;

            float multiplier = _parkingRegistrator.GetTrackSpeedMultiplier();

            if (Mathf.Approximately(multiplier, _speedMultiplier))
                return;

            float normalizedTime = _splineAnimate.NormalizedTime;
            _speedMultiplier = multiplier;
            _splineAnimate.Duration = _baseDuration / _speedMultiplier;
            _splineAnimate.NormalizedTime = normalizedTime;
        }

        private void ConfigureDuration(ISpline spline, float speed)
        {
            _baseDuration = CalculateDuration(spline, speed);
            _speedMultiplier = _parkingRegistrator.GetTrackSpeedMultiplier();
            _splineAnimate.Duration = _baseDuration / _speedMultiplier;
        }

        private float CalculateDuration(ISpline spline, float speed)
        {
            return spline.GetLength() / speed;
        }
    }
}
