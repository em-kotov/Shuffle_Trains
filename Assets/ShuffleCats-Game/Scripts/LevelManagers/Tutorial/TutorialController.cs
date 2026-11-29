using System.Collections.Generic;
using UnityEngine;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.GameManagers;
using ShuffleCats.LevelManagers.Hint;
using ShuffleCats.LevelManagers.WinDetection;
using ShuffleCats.Parking;
using ShuffleCats.Sorting;
using ShuffleCats.Stations;
using ShuffleCats.Tracks;
using ShuffleCats.UI.UIHandlers;
using ShuffleCats.Yandex;

namespace ShuffleCats.LevelManagers.Tutorial
{
    [DefaultExecutionOrder(240)]
    public sealed class TutorialController : MonoBehaviour
    {
        private const float RetryDelaySeconds = 0.2f;

        private static bool _resumePractice;
        private TutorialInteraction _interaction;
        private IReadOnlyList<Subscriber> _cats;
        private CatHintController _hints;
        private TutorialOverlay _overlay;
        private TrackRegistrator _track;
        private SorterRegistrator _sorter;

        private ParkingRegistrator _parking;
        private LossDetector _autoLoose;
        private IReadOnlyList<Station> _stations;
        private SpriteRenderer[] _baskets;
        private int _level;
        private float _retryAt;
        private bool _shown;

        public enum Stage
        {
            FirstCat,
            Baskets,
            LastCat,
            Capacity,
            DemoFirst,
            DemoSecond,
            WaitingForDeadlock,
            FullTrack,
            Blocked,
            OpenSettings,
            Restart,
            PracticeFirst,
            PracticeBlue,
            PracticeLast,
            Hint,
            Finished,
        }

        public Subscriber Target => _interaction?.Target;

        public int CompletedSteps { get; private set; }

        public bool IsRunning { get; private set; }

        public bool IsReadingBaskets => CurrentStage == Stage.Baskets;

        public Stage CurrentStage { get; private set; }

        private int TotalSteps => TutorialLesson.GetTotalSteps(_level, _track.MaxCount);

        private TutorialLesson CurrentLesson => TutorialLesson.GetForStage(CurrentStage, HintSettings.Enabled);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => _resumePractice = false;

        private void Update()
        {
            if (IsRunning == false)
                return;

            bool visible = _interaction.IsGameplayVisible(CurrentStage);
            _overlay.gameObject.SetActive(visible && _shown);
            _interaction.AllowOnly(visible ? Target : null);

            if (visible == false || Target != null || Time.unscaledTime < _retryAt)
                return;

            _retryAt = Time.unscaledTime + RetryDelaySeconds;

            switch (CurrentStage)
            {
                case Stage.Hint:
                    if (_shown)
                        return;

                    _shown = true;
                    _overlay.gameObject.SetActive(true);

                    if (HintSettings.Enabled)
                    {
                        _overlay.ShowButton(_hints.HintButton, CurrentLesson, TotalSteps);
                    }
                    else
                    {
                        ShowLesson(_hints.HintButton.transform as RectTransform);
                    }

                    return;

                case Stage.OpenSettings:
                    if (_interaction.Options.IsVisible)
                    {
                        CurrentStage = Stage.Restart;
                        _overlay.ShowButton(_interaction.Options.RestartButton, CurrentLesson, TotalSteps);
                    }

                    return;

                case Stage.Capacity:
                    if (_shown == false)
                        ShowLesson(_interaction.CapacityIndicator);

                    return;

                case Stage.WaitingForDeadlock:
                    if (_track.CurrentCount == _track.MaxCount && _sorter.IsTrackDeadlocked(_track.CurrentCount))
                    {
                        CurrentStage = Stage.FullTrack;
                        YandexSdk.SetTutorialOpen(true);
                        ShowLesson(_interaction.CapacityIndicator);
                    }

                    return;

                case Stage.Baskets:
                case Stage.FullTrack:
                case Stage.Blocked:
                case Stage.Restart:
                    return;
            }

            bool demo = CurrentStage == Stage.DemoFirst || CurrentStage == Stage.DemoSecond;

            Subscriber next = demo
                ? TutorialCatSelector.FindDemoCat(_cats, _track, _parking)
                : _hints.SuggestTutorialCat();

            if (next == null || next.Clicks == null)
                return;

            _interaction.SetTarget(next);
            _interaction.AllowOnly(Target);
            _shown = true;
            _overlay.gameObject.SetActive(true);
            _overlay.ShowTarget(Target, CurrentLesson, TotalSteps);
        }

        private void OnDisable() => Finish();

        public void Initialize(
            int level,
            IReadOnlyList<Subscriber> cats,
            CatHintController hints,
            TrackRegistrator track,
            SorterRegistrator sorter,
            ParkingRegistrator parking,
            LossDetector autoLoose,
            IReadOnlyList<Station> stations,
            Canvas canvas,
            OptionsUI options,
            UIPanel[] panels)
        {
            if (!TutorialLesson.IsTutorialLevel(level) || cats == null || cats.Count == 0
                || hints == null || canvas == null || stations == null)
                return;

            _level = level;
            _cats = cats;
            _hints = hints;
            _track = track;
            _sorter = sorter;
            _parking = parking;
            _autoLoose = autoLoose;
            _stations = stations;
            if (_track == null || _sorter == null || _parking == null ||
                !TutorialInteraction.TryCreate(canvas, options, panels, cats, OnTargetClicked, out _interaction))
                return;

            var baskets = new List<SpriteRenderer>();

            foreach (Station station in _stations)
            {
                if (station != null && station.ThemeTarget != null)
                    baskets.Add(station.ThemeTarget);
            }

            _baskets = baskets.ToArray();

            _overlay = TutorialOverlay.Create(canvas);
            _overlay.InteractionAllowed = () => IsRunning && _interaction.IsGameplayVisible(CurrentStage);
            _overlay.SkipRequested += OnSkipRequested;
            _overlay.ContinueRequested += OnContinueRequested;
            _overlay.TargetButtonClicking += OnTargetButtonClicking;
            IsRunning = true;
            _hints.TutorialActive = true;

            CurrentStage = level switch
            {
                TutorialLesson.HintsLevel => Stage.Hint,
                TutorialLesson.MatchingLevel => Stage.FirstCat,
                _ when _resumePractice && TutorialLesson.CanDemonstrateDeadlock(track.MaxCount) => Stage.PracticeFirst,
                _ => Stage.Capacity,
            };

            _resumePractice = false;

            if (_autoLoose != null)
                _autoLoose.TutorialOwnsDeadlock = true;

            _interaction.AllowOnly(null);
            _overlay.gameObject.SetActive(false);
        }

        private void OnSkipRequested() => Finish();

        public void Finish()
        {
            if (IsRunning == false)
                return;

            IsRunning = false;
            YandexSdk.SetTutorialOpen(false);
            CurrentStage = Stage.Finished;

            _interaction.RestoreInput();

            if (_hints != null)
                _hints.TutorialActive = false;

            if (_autoLoose != null)
                _autoLoose.TutorialOwnsDeadlock = false;

            if (_overlay != null)
            {
                _overlay.SkipRequested -= OnSkipRequested;
                _overlay.ContinueRequested -= OnContinueRequested;
                _overlay.TargetButtonClicking -= OnTargetButtonClicking;
                _overlay.gameObject.SetActive(false);
                Destroy(_overlay.gameObject);
            }
        }

        private void OnTargetClicked()
        {
            if (IsRunning == false || Target == null || _interaction.IsGameplayVisible(CurrentStage) == false)
                return;

            if (Target.Parking.IsAtBorderCell == false && Target.Parking.isActiveAndEnabled)
                return;

            _interaction.SetTarget(null);
            CompletedSteps++;
            _interaction.AllowOnly(null);
            _overlay.ClearTarget();
            switch (CurrentStage)
            {
                case Stage.FirstCat:
                    CurrentStage = Stage.Baskets;
                    ShowLesson(sprites: _baskets);
                    break;

                case Stage.DemoFirst:
                    CurrentStage = Stage.DemoSecond;
                    break;

                case Stage.DemoSecond:
                    CurrentStage = Stage.WaitingForDeadlock;

                    // Changing the footer before tip 3 is ready would briefly move tip 2.
                    break;

                case Stage.PracticeFirst:
                    CurrentStage = Stage.PracticeBlue;
                    break;

                case Stage.PracticeBlue:
                    CurrentStage = Stage.PracticeLast;
                    break;

                default:
                    Finish();
                    break;
            }

            _retryAt = Time.unscaledTime + RetryDelaySeconds;
        }

        private void ShowLesson(RectTransform focus = null, SpriteRenderer[] sprites = null)
        {
            _shown = true;
            _overlay.gameObject.SetActive(true);
            _overlay.ShowLesson(CurrentLesson, TotalSteps, focus, sprites, capacity: _track.MaxCount);
        }

        private void OnContinueRequested()
        {
            if (IsRunning == false || _interaction.IsGameplayVisible(CurrentStage) == false)
                return;

            switch (CurrentStage)
            {
                case Stage.Hint:
                    Finish();
                    return;

                case Stage.Capacity:
                    if (!TutorialLesson.CanDemonstrateDeadlock(_track.MaxCount))
                    {
                        Finish();
                        return;
                    }

                    CurrentStage = Stage.DemoFirst;
                    break;

                case Stage.Baskets:
                    CurrentStage = Stage.LastCat;
                    break;

                case Stage.FullTrack:
                    CurrentStage = Stage.Blocked;
                    _shown = true;
                    _overlay.gameObject.SetActive(true);
                    Subscriber blue = TutorialCatSelector.FindParked(_cats, CatColor.Blue);
                    _overlay.ShowDeadlockLesson(blue, _cats, _stations, CurrentLesson, TotalSteps);
                    return;

                case Stage.Blocked:
                    CurrentStage = Stage.OpenSettings;
                    YandexSdk.SetTutorialOpen(false);
                    _overlay.ShowButton(_interaction.Options.OpenButton, CurrentLesson, TotalSteps);
                    return;

                default:
                    return;
            }

            _overlay.ShowPending("Waiting for track space...");
            _retryAt = 0;
        }

        private void OnTargetButtonClicking()
        {
            if (IsRunning == false || _interaction.IsGameplayVisible(CurrentStage) == false)
                return;

            switch (CurrentStage)
            {
                case Stage.Restart:
                    _resumePractice = true;
                    break;

                case Stage.Hint:
                    Finish();
                    break;
            }
        }
    }
}
