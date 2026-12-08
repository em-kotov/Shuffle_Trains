using System;
using System.Collections;
using ShuffleCats.Audio;
using ShuffleCats.Car.Movement;
using ShuffleCats.Parking;
using UnityEngine;

namespace ShuffleCats.Car.Parking
{
    public class ParkingCar : MonoBehaviour
    {
        private ParkingRegistrator _parkingRegistrator;
        private Mover _mover;
        private CarOrientation _orientation = CarOrientation.Horizontal;
        private float _signDirection = 1;
        private int _length;
        private Vector3 _carPosition;
        private ParkingCar _pendingBumpedCar;
        private Vector2 _pendingImpactDir;

        public event Action BorderReached;

        public event Action DepartureStarted;

        public event Action<Vector2> BumpReceived;

        public event Action<Vector2> BumpAttempted;

        public IMeowAudio MeowAudio { private get; set; }

        public bool IsMoving { get; private set; }

        public bool IsAtBorderCell { get; private set; }

        public System.Collections.Generic.List<ParkingCar> GetBlockingCars() =>
            _parkingRegistrator.GetBlockingCars(this, _orientation, _signDirection);

        public void Initialize(
            ParkingRegistrator parkingRegistrator,
            Mover mover,
            CarOrientation orientation,
            float sign,
            int length)
        {
            _parkingRegistrator = parkingRegistrator;
            _mover = mover;
            _orientation = orientation;
            _signDirection = sign;
            _length = length;

            _carPosition = transform.position;
            _parkingRegistrator.RegisterCar(_carPosition, this);
            _parkingRegistrator.RegisterTail(
                this,
                _carPosition,
                _orientation,
                _signDirection,
                _length);
        }

        public void OnPress()
        {
            MeowAudio?.PlayMeow();
        }

        public void OnClick()
        {
            const float minimumMoveSqrDistance = 0.0001f;

            if (IsMoving)
                return;

            Vector3 furthestSlotToMoveIn = DetermineNextSlot(out CellOccupancy cellOccupancy, out ParkingCar bumpedCar);

            _pendingBumpedCar = null;
            bool willMove = (furthestSlotToMoveIn - _carPosition).sqrMagnitude > minimumMoveSqrDistance;

            switch (cellOccupancy)
            {
                case CellOccupancy.Car when bumpedCar != null:
                    Vector2 impactDir = _orientation == CarOrientation.Horizontal
                        ? new Vector2(_signDirection, 0f)
                        : new Vector2(0f, _signDirection);

                    if (willMove)
                    {
                        _pendingBumpedCar = bumpedCar;
                        _pendingImpactDir = impactDir;
                        break;
                    }

                    BumpAttempted?.Invoke(impactDir);
                    bumpedCar.PlayBumpEffect(impactDir);
                    break;

                case CellOccupancy.Border:
                    IsAtBorderCell = true;
                    DepartureStarted?.Invoke();

                    if (willMove == false)
                    {
                        BorderReached?.Invoke();
                        return;
                    }

                    break;
            }

            if (willMove)
                StartCoroutine(SmoothMoveTo(furthestSlotToMoveIn));
        }

        public Vector3 DetermineNextSlot(out CellOccupancy cellOccupancy, out ParkingCar bumpedCar)
        {
            _carPosition = transform.position;

            return _parkingRegistrator.GetFurthestCellToMove(
                this,
                _carPosition,
                _orientation,
                _signDirection,
                out cellOccupancy,
                out bumpedCar);
        }

        public void PlayBumpEffect(Vector2 impactDir)
        {
            BumpReceived?.Invoke(impactDir);
        }

        public void Deactivate()
        {
            _parkingRegistrator.UnregisterCar(
                transform.position,
                this,
                _orientation,
                _signDirection,
                _length);
        }

        private void FinishMovement()
        {
            IsMoving = false;

            if (IsAtBorderCell)
            {
                _parkingRegistrator.RegisterCar(transform.position, this);
                _parkingRegistrator.RegisterTail(
                    this,
                    transform.position,
                    _orientation,
                    _signDirection,
                    _length);
                BorderReached?.Invoke();
                return;
            }

            _parkingRegistrator.RegisterCar(transform.position, this);
            _parkingRegistrator.RegisterTail(
                this,
                transform.position,
                _orientation,
                _signDirection,
                _length);

            if (_pendingBumpedCar != null)
            {
                BumpAttempted?.Invoke(_pendingImpactDir);
                _pendingBumpedCar.PlayBumpEffect(_pendingImpactDir);
                _pendingBumpedCar = null;
            }
        }

        private IEnumerator SmoothMoveTo(Vector3 target)
        {
            IsMoving = true;
            _parkingRegistrator.UnregisterCar(
                transform.position,
                this,
                _orientation,
                _signDirection,
                _length);
            _parkingRegistrator.ReserveCells(
                target,
                this,
                _orientation,
                _signDirection,
                _length);

            yield return _mover.MoveTo(target);
            FinishMovement();
        }
    }
}
