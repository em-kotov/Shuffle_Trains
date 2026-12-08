using System;
using System.Collections;
using ShuffleCats.Stations;
using UnityEngine;

namespace ShuffleCats.Car.Scanning
{
    public class Scanner : MonoBehaviour
    {
        private const float ScanIntervalSeconds = 0.01f;
        private const float SphereCastRadius = 0.2f;

        [SerializeField] private Transform _backwardOrigin;
        [SerializeField] private float _bumpedDistance = 0.5f;
        [SerializeField] private float _clearedDistance = 0.9f;

        private LayerMask _carsDetectLayer;
        private LayerMask _stationsDetectLayer;
        private string _carsLayerName = "Cars";
        private string _stationLayerName = "Station";
        private string _stationResetLayerName = "StationReset";
        private bool _isScanning = true;
        private bool _isBlockedByCar;
        private Coroutine _scanRoutine;

        public event Action ObstacleDetected;

        public event Action PathCleared;

        public event Action<Station> StationDetected;

        public event Action ResetDetected;

        public void Initialize()
        {
            _carsDetectLayer = LayerMask.GetMask(_carsLayerName);
            _stationsDetectLayer = LayerMask.GetMask(_stationLayerName, _stationResetLayerName);
            StartScanning();
        }

        public void StartScanning()
        {
            StopScanning();

            if (_backwardOrigin == null)
                return;

            _isScanning = true;
            _isBlockedByCar = false;
            _scanRoutine = StartCoroutine(RaycastWithInterval());
        }

        public void ResumeTracking()
        {
            if (_isBlockedByCar)
                ObstacleDetected?.Invoke();
            else
                PathCleared?.Invoke();
        }

        public void StopScanning()
        {
            _isScanning = false;

            if (_scanRoutine != null)
            {
                StopCoroutine(_scanRoutine);
                _scanRoutine = null;
            }
        }

        private void OnDrawGizmos()
        {
            const float castOriginPadding = 0.05f;

            if (_backwardOrigin == null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawRay(_backwardOrigin.position, -_backwardOrigin.forward * _clearedDistance);
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(_backwardOrigin.position, _backwardOrigin.forward * _clearedDistance);

            float backOffset = SphereCastRadius + castOriginPadding;
            Vector3 sphereStart = _backwardOrigin.position -
                                (_backwardOrigin.forward * backOffset);
            Vector3 sphereEnd = sphereStart +
                                (_backwardOrigin.forward * (_clearedDistance + backOffset));
            Gizmos.DrawWireSphere(sphereStart, SphereCastRadius);
            Gizmos.DrawWireSphere(sphereEnd, SphereCastRadius);
        }

        private IEnumerator RaycastWithInterval()
        {
            WaitForSeconds wait = new WaitForSeconds(ScanIntervalSeconds);

            while (_isScanning)
            {
                Physics.SyncTransforms();
                ScanForCars(_backwardOrigin.position, -_backwardOrigin.forward);
                ScanForStations(_backwardOrigin.position, _backwardOrigin.forward);

                yield return wait;
            }
        }

        private void ScanForCars(Vector3 origin, Vector3 direction)
        {
            bool carBlocking = false;
            float threshold;

            if (_isBlockedByCar)
            {
                threshold = _clearedDistance;
            }
            else
            {
                threshold = _bumpedDistance;
            }

            if (Physics.Raycast(origin, direction, out RaycastHit hit, _clearedDistance, _carsDetectLayer))
            {
                carBlocking = hit.distance <= threshold;
            }

            UpdateBlockedState(carBlocking);
        }

        private void ScanForStations(Vector3 origin, Vector3 direction)
        {
            const float castOriginPadding = 0.05f;

            float backOffset = SphereCastRadius + castOriginPadding;
            Vector3 castOrigin = origin - (direction * backOffset);
            float castDistance = _clearedDistance + backOffset;

            if (!Physics.SphereCast(
                castOrigin,
                SphereCastRadius,
                direction,
                out RaycastHit hit,
                castDistance,
                _stationsDetectLayer))
                return;

            int hitLayer = hit.transform.gameObject.layer;

            if (hitLayer == LayerMask.NameToLayer(_stationLayerName))
            {
                if (hit.transform.TryGetComponent(out Station foundStation))
                    InvokeStation(foundStation);
            }
            else if (hitLayer == LayerMask.NameToLayer(_stationResetLayerName))
            {
                InvokeReset();
            }
        }

        private void UpdateBlockedState(bool carBlocking)
        {
            if (carBlocking == _isBlockedByCar)
                return;

            _isBlockedByCar = carBlocking;

            if (carBlocking)
            {
                ObstacleDetected?.Invoke();
            }
            else
            {
                PathCleared?.Invoke();
            }
        }

        private void InvokeStation(Station foundStation)
        {
            StationDetected?.Invoke(foundStation);
        }

        private void InvokeReset()
        {
            ResetDetected?.Invoke();
        }
    }
}
