using System;
using System.Collections;
using ShuffleCats.Car.Movement;
using ShuffleCats.Parking;
using ShuffleCats.Tracks;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace ShuffleCats.Car.Splines
{
    public class SplineCar : MonoBehaviour
    {
        private const float TrackEntrySpeedMultiplier = 1.5f;

        private int _carsMask;

        private Mover _mover;
        private Transform _carHead;
        private TrackRegistrator _trackRegistrator;
        private SplineContainer _track;
        private SplineContainer _exitTrack;
        private SplineOperator _splineOperator;
        private Vector3 _currentPosition;
        private Vector3 _enterPoint;
        private Vector3 _exitEndPosition;

        private float _interpolatedSplinePosition;
        private float _speed;
        private float _searchMin;
        private float _searchMax;

        public event Action TrackEntered;

        public event Action TrackEntryStarted;

        public bool HasEnteredTrack { get; private set; }

        public bool IsOnExit { get; private set; }

        public void Initialize(
            Mover mover,
            Transform carHead,
            SplineAnimate splineAnimate,
            SplineContainer track,
            float speed,
            float searchMin,
            float searchMax,
            TrackRegistrator trackRegistrator,
            SplineContainer exitTrack,
            SplineOperator splineOperator,
            ParkingRegistrator parkingRegistrator)
        {
            _mover = mover;
            _carHead = carHead;
            _trackRegistrator = trackRegistrator;
            _track = track;
            _exitTrack = exitTrack;
            _splineOperator = splineOperator;
            _speed = speed;
            _searchMin = searchMin;
            _searchMax = searchMax;

            _splineOperator.Initialize(splineAnimate, parkingRegistrator);
            IsOnExit = false;
            HasEnteredTrack = false;
        }

        public void GoToTrack()
        {
            StartCoroutine(EnterTrackWithPause());
        }

        public void Stop()
        {
            _splineOperator.Pause();
        }

        public void Play()
        {
            _splineOperator.Play();
        }

        public bool IsReachedEnd()
        {
            const float endReachedDistance = 1f;
            return (_carHead.position - _exitEndPosition).sqrMagnitude <= endReachedDistance * endReachedDistance;
        }

        public void SwitchSplineToNearest()
        {
            StartCoroutine(SwitchSplineRoutine());
        }

        public void Unregister()
        {
            _trackRegistrator.Unregister();
        }

        private void Awake() => _carsMask = LayerMask.GetMask("Cars");

        private IEnumerator SwitchSplineRoutine()
        {
            Vector3 target = _splineOperator.PrepareSwitchToNearest(
                _exitTrack,
                _carHead.position,
                _speed,
                out float targetT);

            yield return _mover.MoveTo(target);

            _splineOperator.ApplyNormalizedTime(targetT);

            const float normalizedSplineEnd = 1f;
            _exitEndPosition = _exitTrack.EvaluatePosition(normalizedSplineEnd);
            IsOnExit = true;
        }

        private IEnumerator EnterTrackWithPause()
        {
            const float clearanceCheckIntervalSeconds = 0.1f;
            const float entryApproachFraction = 0.1f;

            _currentPosition = _carHead.position;
            _enterPoint = _trackRegistrator.GetEntryPoint(
                _currentPosition,
                _searchMin,
                _searchMax,
                out _interpolatedSplinePosition);

            WaitForSeconds clearanceWait = new WaitForSeconds(clearanceCheckIntervalSeconds);

            while (IsEntryClear() == false)
            {
                yield return clearanceWait;
                _enterPoint = _trackRegistrator.GetEntryPoint(
                    _currentPosition,
                    _searchMin,
                    _searchMax,
                    out _interpolatedSplinePosition);
            }

            TrackEntryStarted?.Invoke();
            Coroutine approach = _mover.MoveToPercent(_enterPoint, entryApproachFraction, TrackEntrySpeedMultiplier);
            _carHead.LookAt(_enterPoint);
            yield return approach;

            Coroutine entry = _mover.MoveTo(_enterPoint, TrackEntrySpeedMultiplier);
            _carHead.LookAt(_enterPoint);
            yield return entry;

            _splineOperator.EnableSplineAnimate(_track, _interpolatedSplinePosition, _speed);
            HasEnteredTrack = true;
            TrackEntered?.Invoke();
        }

        private bool IsEntryClear()
        {
            const float minimumTangentSqrMagnitude = 0.0001f;

            if (_carHead.TryGetComponent<BoxCollider>(out BoxCollider col) == false)
                return true;

            SplineUtility.Evaluate(
                _track.Spline,
                _interpolatedSplinePosition,
                out float3 _,
                out float3 tangent3,
                out float3 _);
            Vector3 worldTangent = _track.transform.TransformDirection((Vector3)tangent3);

            if (worldTangent.sqrMagnitude < minimumTangentSqrMagnitude)
                return true;

            worldTangent = worldTangent.normalized;

            float scale = _carHead.lossyScale.z;
            float halfSize = col.size.z * 0.5f * scale;
            float centerZ = col.center.z * scale;
            float forwardExtent = centerZ + halfSize;
            float backwardExtent = halfSize - centerZ;
            const float safety = 0.3f;

            if (Physics.Raycast(_enterPoint, worldTangent, forwardExtent + safety, _carsMask))
                return false;

            return !Physics.Raycast(_enterPoint, -worldTangent, backwardExtent + safety, _carsMask);
        }
    }
}
