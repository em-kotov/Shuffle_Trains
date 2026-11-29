using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using ShuffleCats.Car.Effects;
using ShuffleCats.Car.Input;
using ShuffleCats.Car.Movement;
using ShuffleCats.Car.Parking;
using ShuffleCats.Car.Scanning;
using ShuffleCats.Car.Sorting;
using ShuffleCats.Car.Splines;
using ShuffleCats.Parking;
using ShuffleCats.Passengers;
using ShuffleCats.Sorting;
using ShuffleCats.Stations;
using ShuffleCats.Tracks;
using ShuffleCats.Utility;

namespace ShuffleCats.Car.Subscribers
{
    public class Subscriber : MonoBehaviour
    {
        [SerializeField] private CarOrientation _orientation = CarOrientation.Horizontal;
        [SerializeField] private float _signDirection = 1;
        [SerializeField] private int _length;

        [Header("References")]
        [SerializeField] private ParkingCar _parkingCar;
        [SerializeField] private Transform _carHead;
        [SerializeField] private Mover _mover;
        [SerializeField] private SplineCar _splineCar;
        [SerializeField] private SorterCar _sorterCar;
        [SerializeField] private SplineAnimate _splineAnimate;
        [SerializeField] private ClickDetector _clickDetector;
        [SerializeField] private Scanner _scanner;
        [SerializeField] private SplineOperator _splineOperator;
        [SerializeField] private SpriteRenderer _catTexture;
        [SerializeField] private ScaleAnimation _scaleAnimation;
        [SerializeField] private BumpAnimation _bumpAnimation;
        [SerializeField] private NudgeAnimation _nudgeAnimation;
        [SerializeField] private RotationFixer _rotationFixer;
        [SerializeField] private SpriteFacingLock _spriteFacingLock;

        [Header("Passengers Setup")]
        [SerializeField] private int _totalPassengersCount;
        [SerializeField] private CatColor _carColor;
        [SerializeField] private List<CatColor> _colors;
        [SerializeField] private List<Transform> _holdPoints;

        private ParkingRegistrator _parkingRegistrator;
        private TrackRegistrator _trackRegistrator;
        private SorterRegistrator _sorterRegistrator;
        private SplineContainer _trackSpline;
        private SplineContainer _exitSpline;
        private float _trackSpeed = 16f;
        private float _slideDuration = 0.3f;
        private float _searchMin;
        private float _searchMax;
        private float _waitTime;
        private bool _listening;
        private bool _parkingActive;
        private bool _trackActive;
        private bool _isWaitingForTrack = false;
        private List<Passenger> _passengers;
        private CatRunningTrail _runningTrail;
        private CatTrackIndicator _trackIndicator;

        public event Action<Subscriber> EndReached;

        public ParkingCar Parking => _parkingCar;

        public SorterCar Sorter => _sorterCar;

        public SpriteRenderer CatSprite => _catTexture;

        private bool SingleCatFacesRight => CatColorCatalog.Default.Find(_carColor)?.SingleCatFacesRight ?? false;

        public CatColor Color => _carColor;

        public int SeatCount => _holdPoints.Count;

        public PassengerTracker Passengers => _sorterCar.Passengers;

        public ClickDetector Clicks => _clickDetector;

        public bool IsOnTrack { get; private set; }

        private void OnDrawGizmos()
        {
            const float holdPointGizmoRadius = 0.15f;

            if (_holdPoints != null)
            {
                for (int i = 0; i < _holdPoints.Count; i++)
                {
                    if (_holdPoints[i] == null)
                        continue;

                    Gizmos.color = ColorHelper.GetGizmoColor(_carColor);
                    Gizmos.DrawWireSphere(_holdPoints[i].position, holdPointGizmoRadius);
                }
            }
        }

        public void Configure(
            CarOrientation orientation,
            float signDirection,
            bool invertFlip,
            bool trackFlipSeparate,
            bool invertFlipTrack,
            bool applyRotationFix,
            bool rotateFixLeft,
            List<CatColor> passengers)
        {
            _orientation = orientation;
            _signDirection = signDirection;

            if (passengers != null)
            {
                _colors = new List<CatColor>(passengers);
            }
            else
            {
                _colors = new List<CatColor>();
            }

            _totalPassengersCount = _colors.Count;

            SpriteFacingLock facingLock;

            if (_spriteFacingLock != null)
            {
                facingLock = _spriteFacingLock;
            }
            else if (_catTexture != null)
            {
                facingLock = _catTexture.GetComponent<SpriteFacingLock>();
            }
            else
            {
                facingLock = null;
            }

            if (facingLock != null)
            {
                _spriteFacingLock = facingLock;
                facingLock.SetInvertFlip(invertFlip);
                facingLock.SetTrackFlip(trackFlipSeparate, invertFlipTrack);

                if (_length == 1)
                {
                    Vector3 direction;

                    if (orientation == CarOrientation.Horizontal)
                    {
                        direction = Vector3.right * signDirection;
                    }
                    else
                    {
                        direction = Vector3.forward * signDirection;
                    }

                    facingLock.SetParkingDirection(direction, SingleCatFacesRight);
                }
            }

            if (_rotationFixer != null)
                _rotationFixer.SetConfig(applyRotationFix, rotateFixLeft);
        }

        public void Initialize(
            ParkingRegistrator parkingRegistrator,
            SplineContainer trackSpline,
            TrackRegistrator trackRegistrator,
            float trackSpeed,
            float slideDuration,
            float waitTime,
            SplineContainer exitSpline,
            Passenger passengerPrefab,
            SorterRegistrator sorterRegistrator,
            float searchMin = 0f,
            float searchMax = 1f)
        {
            const float verticalFaceX = 0.53f;
            const float verticalFaceY = 0.68f;
            const float rightFacingFaceX = 0.65f;
            const float leftFacingFaceX = 0.38f;
            const float horizontalFaceY = 0.55f;

            _parkingRegistrator = parkingRegistrator;
            _trackRegistrator = trackRegistrator;
            _sorterRegistrator = sorterRegistrator;
            _trackSpline = trackSpline;
            _exitSpline = exitSpline;
            _trackSpeed = trackSpeed;
            _slideDuration = slideDuration;
            _waitTime = waitTime;
            _searchMin = searchMin;
            _searchMax = searchMax;
            IsOnTrack = false;

            ActivateParkingCar();
            _mover.Initialize(_carHead, _slideDuration);
            List<Passenger> pass = CreatePassengers(passengerPrefab);
            _sorterCar.Initialize(pass, _holdPoints, _carColor, sorterRegistrator);

            _scaleAnimation.Activate(_catTexture.transform);
            _runningTrail = GetComponent<CatRunningTrail>();

            if (_runningTrail == null)
                _runningTrail = gameObject.AddComponent<CatRunningTrail>();

            Vector3 parkingDirection;

            if (_orientation == CarOrientation.Horizontal)
            {
                parkingDirection = Vector3.right * _signDirection;
            }
            else
            {
                parkingDirection = Vector3.forward * _signDirection;
            }

            _runningTrail.Initialize(_catTexture, _carHead, _carColor, parkingDirection);
            _trackIndicator = GetComponent<CatTrackIndicator>();

            if (_trackIndicator == null)
                _trackIndicator = gameObject.AddComponent<CatTrackIndicator>();

            Vector2 faceAnchor;

            if (_length > 1)
            {
                faceAnchor = new Vector2(verticalFaceX, verticalFaceY);
            }
            else
            {
                float faceX;

                if (SingleCatFacesRight)
                {
                    faceX = rightFacingFaceX;
                }
                else
                {
                    faceX = leftFacingFaceX;
                }

                faceAnchor = new Vector2(faceX, horizontalFaceY);
            }

            _trackIndicator.Initialize(_catTexture, faceAnchor);
        }

        private IEnumerator OnBorderArrivalRoutine()
        {
            WaitForSeconds wait = new (_waitTime);
            bool canEnterTrack = _trackRegistrator.HasAvailableSlot();

            while (canEnterTrack == false)
            {
                yield return wait;
                canEnterTrack = _trackRegistrator.HasAvailableSlot();
            }

            _trackRegistrator.Reserve();
            DeactivateParkingCar();
            ActivateSplineCar();
        }

        private void OnBorderArrival()
        {
            if (_isWaitingForTrack)
                return;

            _isWaitingForTrack = true;
            _trackIndicator?.ShowWaiting();
            StartCoroutine(OnBorderArrivalRoutine());
        }

        private void ActivateSplineCar()
        {
            _splineCar.enabled = true;
            _splineCar.Initialize(
                _mover,
                _carHead,
                _splineAnimate,
                _trackSpline,
                _trackSpeed,
                _searchMin,
                _searchMax,
                _trackRegistrator,
                _exitSpline,
                _splineOperator,
                _parkingRegistrator);

            _trackActive = true;
            if (_listening)
                SubscribeTrack();

            _runningTrail?.Begin();
            _splineCar.GoToTrack();
        }

        private void OnTrackEntered()
        {
            IsOnTrack = true;
            _trackIndicator?.Hide();
            _sorterRegistrator.MarkOnTrack(_sorterCar);
            _rotationFixer.ApplyFix();

            if (_spriteFacingLock != null)
                _spriteFacingLock.SwitchToTrackFlip();

            _scanner.Initialize();
        }

        private void OnTrackEntryStarted()
        {
            _trackIndicator?.ShowReady();
        }

        private void OnParkingDepartureStarted()
        {
            if (_isWaitingForTrack == false)
                _trackIndicator?.ShowReady();
        }

        private void OnEnable()
        {
            _listening = true;
            if (_parkingActive)
            {
                SubscribeParking();
                if (_parkingCar.IsAtBorderCell && !_parkingCar.IsMoving)
                    OnBorderArrival();
            }

            if (_trackActive)
            {
                SubscribeTrack();
                if (!IsOnTrack && _splineCar.HasEnteredTrack)
                    OnTrackEntered();
                else if (IsOnTrack && !_sorterCar.IsSorting && !_sorterCar.IsFinished)
                    _scanner.ResumeTracking();
            }
        }

        private void OnDisable()
        {
            _listening = false;
            if (_parkingActive)
                UnsubscribeParking();

            if (_trackActive)
                UnsubscribeTrack();
        }

        private void SubscribeParking()
        {
            _clickDetector.Pressed += _parkingCar.OnPress;
            _clickDetector.Clicked += _parkingCar.OnClick;
            _parkingCar.BorderReached += OnBorderArrival;
            _parkingCar.DepartureStarted += OnParkingDepartureStarted;
            _parkingCar.BumpReceived += OnBumpReceived;
            _parkingCar.BumpAttempted += OnBumpAttempted;
            _bumpAnimation.Finished += OnBumpFinished;
            _nudgeAnimation.Finished += OnNudgeFinished;
        }

        private void UnsubscribeParking()
        {
            _clickDetector.Pressed -= _parkingCar.OnPress;
            _clickDetector.Clicked -= _parkingCar.OnClick;
            _parkingCar.BorderReached -= OnBorderArrival;
            _parkingCar.DepartureStarted -= OnParkingDepartureStarted;
            _parkingCar.BumpReceived -= OnBumpReceived;
            _parkingCar.BumpAttempted -= OnBumpAttempted;
            _bumpAnimation.Finished -= OnBumpFinished;
            _nudgeAnimation.Finished -= OnNudgeFinished;
        }

        private void SubscribeTrack()
        {
            _scanner.ObstacleDetected += OnBlockedAhead;
            _scanner.PathCleared += OnPathCleared;
            _scanner.StationDetected += OnStationFound;
            _scanner.ResetDetected += OnResetFound;
            _splineCar.TrackEntered += OnTrackEntered;
            _splineCar.TrackEntryStarted += OnTrackEntryStarted;
        }

        private void UnsubscribeTrack()
        {
            _scanner.ObstacleDetected -= OnBlockedAhead;
            _scanner.PathCleared -= OnPathCleared;
            _scanner.StationDetected -= OnStationFound;
            _scanner.ResetDetected -= OnResetFound;
            _splineCar.TrackEntered -= OnTrackEntered;
            _splineCar.TrackEntryStarted -= OnTrackEntryStarted;
        }

        private void ActivateParkingCar()
        {
            _parkingCar.Initialize(_parkingRegistrator, _mover, _orientation, _signDirection, _length);

            _parkingActive = true;
            if (_listening)
                SubscribeParking();
        }

        private void DeactivateParkingCar()
        {
            if (_listening)
                UnsubscribeParking();

            _parkingActive = false;
            _parkingCar.Deactivate();
            _parkingCar.enabled = false;
        }

        private void OnBumpReceived(Vector2 impactDir)
        {
            _trackIndicator?.ShowBump();
            _scaleAnimation.Deactivate();
            _bumpAnimation.Activate(_catTexture.transform, impactDir);
        }

        private void OnBumpFinished()
        {
            _scaleAnimation.Activate(_catTexture.transform);
        }

        private void OnBumpAttempted(Vector2 impactDir)
        {
            _trackIndicator?.ShowBump();
            _scaleAnimation.Deactivate();
            _nudgeAnimation.Activate(_catTexture.transform, impactDir);
        }

        private void OnNudgeFinished()
        {
            _scaleAnimation.Activate(_catTexture.transform);
        }

        private void OnBlockedAhead()
        {
            _splineCar.Stop();
        }

        private void OnPathCleared()
        {
            _splineCar.Play();
        }

        private void OnResetFound()
        {
            if (_sorterCar.IsFinished)
                return;

            _sorterCar.ResetStationProgress();
        }

        private void OnStationFound(Station station)
        {
            if (_sorterCar.IsFinished)
                return;

            if (_sorterCar.HasVisitedStation(station))
                return;

            _splineCar.Stop();
            _scanner.StopScanning();

            _sorterCar.Sort(station);

            StartCoroutine(WaitFinishSorting());
        }

        private IEnumerator WaitFinishSorting()
        {
            yield return new WaitUntil(() => _sorterCar.IsSorting == false);

            if (_sorterCar.IsFinished)
            {
                _trackIndicator?.ShowExitReaction();
                _splineCar.SwitchSplineToNearest();
                yield return new WaitUntil(() => _splineCar.IsOnExit == true);
                StartCoroutine(WaitCompletedExit());
            }

            _splineCar.Play();
            _scanner.StartScanning();
        }

        private IEnumerator WaitCompletedExit()
        {
            yield return new WaitUntil(() => _splineCar.IsReachedEnd() == true);

            _scanner.StopScanning();

            _splineCar.Unregister();
            _splineCar.Stop();
            if (_carHead.TryGetComponent(out Collider headCollider))
                headCollider.enabled = false;

            _scaleAnimation.Deactivate();

            if (_trackActive && _listening)
                UnsubscribeTrack();

            _trackActive = false;
            gameObject.SetActive(false);
            EndReached?.Invoke(this);
        }

        private List<Passenger> CreatePassengers(Passenger passengerPrefab)
        {
            _passengers = new ();

            if (_colors.Count < _totalPassengersCount)
            {
                Debug.LogWarning("Subscriber - missing colors for passengers");
            }

            for (int i = 0; i < _totalPassengersCount; i++)
            {
                Passenger passenger = Instantiate(passengerPrefab, transform.position, Quaternion.identity);
                passenger.AssignColor(_colors[i]);
                _passengers.Add(passenger);
            }

            return _passengers;
        }
    }
}
