using System.Collections;
using ShuffleCats.Parking;
using ShuffleCats.Sorting;
using ShuffleCats.Tracks;
using ShuffleCats.UI.UIHandlers;
using UnityEngine;

namespace ShuffleCats.LevelManagers.WinDetection
{
    public class LossDetector : MonoBehaviour
    {
        [SerializeField] private LossUI _looseUI;

        private ParkingRegistrator _parkingRegistrator;
        private SorterRegistrator _sorterRegistrator;
        private TrackRegistrator _trackRegistrator;
        private Coroutine _checkRoutine;
        private bool _isInitialized;

        public bool TutorialOwnsDeadlock { get; set; }

        public void Initialize(
            ParkingRegistrator parkingRegistrator,
            SorterRegistrator sorterRegistrator,
            TrackRegistrator trackRegistrator)
        {
            HideWindow();
            _parkingRegistrator = parkingRegistrator;
            _sorterRegistrator = sorterRegistrator;
            _trackRegistrator = trackRegistrator;
            _isInitialized = true;

            if (isActiveAndEnabled)
                StartChecking();
        }

        public bool IsTrackDeadlocked(int occupiedSlots) => _sorterRegistrator.IsTrackDeadlocked(occupiedSlots);

        private void OnEnable()
        {
            if (_isInitialized)
                StartChecking();
        }

        private void OnDisable()
        {
            StopChecking();
        }

        private void StartChecking()
        {
            StopChecking();
            _checkRoutine = StartCoroutine(StartCheck());
        }

        private void StopChecking()
        {
            if (_checkRoutine == null)
                return;

            StopCoroutine(_checkRoutine);
            _checkRoutine = null;
        }

        private IEnumerator StartCheck()
        {
            const float lossCheckDelaySeconds = 6f;

            WaitForSeconds wait = new WaitForSeconds(lossCheckDelaySeconds);

            yield return wait;
            while (enabled && _sorterRegistrator.HasUnfinishedCars && !ShouldShowLoss())
                yield return wait;

            if (enabled && _sorterRegistrator.HasUnfinishedCars)
                ShowWindow();
        }

        private bool ShouldShowLoss()
        {
            if (TutorialOwnsDeadlock)
                return false;

            int trackCount = _trackRegistrator.CurrentCount;
            bool stalledTrack = IsTrackDeadlocked(trackCount);
            if (stalledTrack && !_trackRegistrator.HasAvailableSlot())
                return true;

            return (trackCount == 0 || stalledTrack) && !_parkingRegistrator.HasMovingCars()
                && !_parkingRegistrator.CanAnyCarMove();
        }

        private void ShowWindow()
        {
            _looseUI.ShowWindow();
        }

        private void HideWindow()
        {
            _looseUI.HideWindow();
        }
    }
}
