using System.Collections.Generic;
using ShuffleCats.Audio;
using ShuffleCats.Car.Parking;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.GameManagers;
using ShuffleCats.Languages;
using ShuffleCats.Parking;
using ShuffleCats.Sorting;
using ShuffleCats.Stations;
using ShuffleCats.Tracks;
using ShuffleCats.UI.UIHandlers;
using ShuffleCats.Yandex;
using UnityEngine;

namespace ShuffleCats.LevelManagers.Hint
{
    [DefaultExecutionOrder(220)]
    public sealed class CatHintController : MonoBehaviour, IAudioConsumer
    {
        private readonly List<Subscriber> TrackOrder = new List<Subscriber>();
        [SerializeField]
        [Min(1f)]
        private float _idleSeconds = 8f;
        [SerializeField]
        [Min(1f)]
        private float _lastCatIdleSeconds = 5f;
        [SerializeField]
        [Min(1f)]
        private float _highlightSeconds = 5f;

        private IReadOnlyList<Subscriber> _cats;
        private IReadOnlyList<Station> _stations;
        private ParkingRegistrator _parking;
        private TrackRegistrator _track;
        private UIPanel[] _panels;
        private Canvas _canvas;
        private RectTransform _root;
        private RectTransform _highlight;
        private CanvasGroup _highlightGroup;
        private CatHintGraphic _highlightGraphic;
        private TMPro.TMP_Text _feedback;
        private Subscriber _suggestion;
        private float _idle;
        private float _shownAt;
        private float _nextAttempt;
        private float _feedbackUntil;
        private int _requestedFrame = -1;
        private int _revision;
        private bool _pendingRequest;

        public IGameAudio GameAudio { private get; set; }

        public bool TutorialActive { get; set; }

        public UnityEngine.UI.Button HintButton { get; private set; }

        public void Initialize(
            IReadOnlyList<Subscriber> cats,
            IReadOnlyList<Station> stations,
            ParkingRegistrator parking,
            TrackRegistrator track,
            Canvas canvas,
            UIPanel[] panels)
        {
            const int hintButtonSize = 60;
            const int feedbackFontSize = 17;

            ClearHint();
            TrackOrder.Clear();
            _pendingRequest = false;
            _idle = _feedbackUntil = _nextAttempt = 0;

            _cats = cats;
            _stations = stations;
            _parking = parking;
            _track = track;
            _panels = panels;
            if (_canvas == canvas && HintButton != null)
                return;

            ReleaseControls();
            _canvas = canvas;
            ResponsiveGameUI responsive = canvas.GetComponent<ResponsiveGameUI>();

            if (responsive != null)
            {
                _root = responsive.SafeRoot;
            }
            else
            {
                _root = canvas.transform as RectTransform;
            }

            _highlight = CreateRect("CatHintHighlight", typeof(CanvasGroup), typeof(CatHintGraphic));
            _highlight.SetAsFirstSibling();
            _highlightGraphic = _highlight.GetComponent<CatHintGraphic>();
            _highlightGraphic.raycastTarget = false;
            _highlight.anchorMin = Vector2.zero;
            _highlight.anchorMax = Vector2.one;
            _highlight.offsetMin = _highlight.offsetMax = Vector2.zero;
            _highlightGroup = _highlight.GetComponent<CanvasGroup>();
            _highlightGroup.blocksRaycasts = false;
            _highlightGroup.interactable = false;
            _highlight.gameObject.SetActive(false);

            RectTransform button = CreateRect("HintButton", typeof(HintLampGraphic), typeof(UnityEngine.UI.Button));
            button.SetAsFirstSibling();
            button.sizeDelta = Vector2.one * hintButtonSize;
            HintButton = button.GetComponent<UnityEngine.UI.Button>();
            HintButton.targetGraphic = button.GetComponent<HintLampGraphic>();
            var colors = HintButton.colors;
            colors.highlightedColor = new Color(1f, 0.97f, 0.84f);
            colors.pressedColor = new Color(0.88f, 0.79f, 0.60f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = HintLampGraphic.DisabledTint;
            HintButton.colors = colors;
            button.gameObject.SetActive(isActiveAndEnabled);
            if (isActiveAndEnabled)
                HintButton.onClick.AddListener(OnHintClicked);

            if (responsive != null)
                responsive.RegisterHintButton(button);

            RectTransform feedback = CreateRect("HintFeedback", typeof(TMPro.TextMeshProUGUI));
            feedback.SetAsFirstSibling();
            feedback.anchorMin = feedback.anchorMax = new Vector2(0.5f, 0);
            feedback.pivot = new Vector2(0.5f, 0);
            feedback.anchoredPosition = new Vector2(0, 88);
            feedback.sizeDelta = new Vector2(320, 42);
            _feedback = feedback.GetComponent<TMPro.TMP_Text>();

            var labels = canvas.GetComponentsInChildren<TMPro.TMP_Text>(true);
            TMPro.TMP_FontAsset font = null;
            for (int i = 0; i < labels.Length && font == null; i++)
            {
                if (labels[i] == _feedback || labels[i].font == null)
                    continue;

                font = labels[i].font;
            }

            if (font != null)
                _feedback.font = font;

            _feedback.fontSize = feedbackFontSize;
            _feedback.alignment = TMPro.TextAlignmentOptions.Center;
            _feedback.color = new Color32(92, 66, 49, 255);
            _feedback.raycastTarget = false;
            feedback.gameObject.SetActive(false);
        }

        public void OnHintClicked()
        {
            if (CanShowHints() == false)
                return;

            GameAudio?.PlayUIClick();
            ClearHint();
            _requestedFrame = Time.frameCount;
            _pendingRequest = true;
            _idle = 0;
            _nextAttempt = 0;
        }

        public Subscriber SuggestTutorialCat()
        {
            if (_cats == null || _parking.HasMovingCars() || _track.HasAvailableSlot() == false || IsInTransition())
                return null;

            return ChooseCat();
        }

        private static bool HasNewTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase == TouchPhase.Began)
                    return true;
            }

            return false;
        }

        private void Update()
        {
            const float hintRetryDelaySeconds = 0.5f;

            if (_cats == null)
                return;

            bool allowed = CanShowHints();
            int waiting = 0;

            for (int i = 0; i < _cats.Count; i++)
            {
                Subscriber cat = _cats[i];
                if (cat == null || cat.gameObject.activeInHierarchy == false)
                    continue;

                if (cat.Parking.isActiveAndEnabled && cat.Parking.IsAtBorderCell == false)
                    waiting++;

                if (cat.IsOnTrack && TrackOrder.Contains(cat) == false)
                    TrackOrder.Add(cat);
            }

            HintButton.gameObject.SetActive(true);
            HintButton.interactable = HintSettings.Enabled;

            if (allowed == false || waiting == 0)
            {
                ClearHint();
                _pendingRequest = false;
                _idle = 0;
                _feedback.gameObject.SetActive(false);
                return;
            }

            bool inputStarted = Input.anyKeyDown || Input.GetMouseButtonDown(0) || HasNewTouch();
            if (inputStarted && _requestedFrame != Time.frameCount)
            {
                ClearHint();
                _pendingRequest = false;
                _idle = 0;
                _feedback.gameObject.SetActive(false);
            }

            _idle += Time.deltaTime;
            _feedback.gameObject.SetActive(Time.unscaledTime < _feedbackUntil);

            if (_suggestion != null)
            {
                if (_suggestion.Parking.isActiveAndEnabled == false || _suggestion.Parking.IsMoving ||
                    _suggestion.Parking.IsAtBorderCell || Time.time - _shownAt >= _highlightSeconds ||
                    CalculateRevision() != _revision)
                {
                    ClearHint();
                    _idle = 0;
                }

                return;
            }

            if (_pendingRequest == false)
            {
                float idleThreshold = waiting == 1 ? _lastCatIdleSeconds : _idleSeconds;
                if (_idle < idleThreshold)
                    return;
            }

            if (Time.time < _nextAttempt)
                return;

            _nextAttempt = Time.time + hintRetryDelaySeconds;

            if (_parking.HasMovingCars() || _track.HasAvailableSlot() == false || IsInTransition())
            {
                if (_pendingRequest)
                    ShowFeedback("Wait for the cats…");

                return;
            }

            Subscriber next = ChooseCat();

            if (next != null)
            {
                _suggestion = next;
                _shownAt = Time.time;
                _revision = CalculateRevision();
                _highlight.gameObject.SetActive(true);
                _feedbackUntil = 0;
            }
            else if (_pendingRequest)
            {
                ShowFeedback("No clear hint — try another approach");
            }

            _pendingRequest = false;
            _idle = 0;
        }

        private void LateUpdate()
        {
            const float pulseFrequencyMultiplier = 1.5f;
            const float fadeOutSeconds = 0.4f;
            const float minimumPulseOpacity = 0.8f;
            const float fadeInSeconds = 0.2f;
            const float pulseOpacityRange = 0.2f;

            if (_suggestion == null || _highlight.gameObject.activeSelf == false)
                return;

            Camera camera = Camera.main;

            if (camera == null)
                return;

            float age = Time.time - _shownAt;
            float pulse = 0.5f + (0.5f * Mathf.Sin(age * Mathf.PI * pulseFrequencyMultiplier));
            _highlightGraphic.Follow(_suggestion.CatSprite, camera, _canvas, age);
            _highlightGroup.alpha = Mathf.Clamp01(age / fadeInSeconds)
                * Mathf.Clamp01((_highlightSeconds - age) / fadeOutSeconds) * (minimumPulseOpacity
                + (pulseOpacityRange * pulse));
        }

        private void OnEnable()
        {
            if (HintButton != null)
                HintButton.onClick.AddListener(OnHintClicked);
        }

        private void OnDisable()
        {
            ClearHint();

            if (HintButton != null)
            {
                HintButton.onClick.RemoveListener(OnHintClicked);
                HintButton.gameObject.SetActive(false);
            }

            if (_feedback != null)
                _feedback.gameObject.SetActive(false);
        }

        private void OnDestroy() => ReleaseControls();

        private void ReleaseControls()
        {
            if (HintButton != null)
            {
                if (_canvas != null && _canvas.TryGetComponent(out ResponsiveGameUI responsive))
                    responsive.UnregisterHintButton((RectTransform)HintButton.transform);

                HintButton.onClick.RemoveListener(OnHintClicked);
                HintButton.gameObject.SetActive(false);
                Destroy(HintButton.gameObject);
            }

            if (_highlight != null)
                Destroy(_highlight.gameObject);

            if (_feedback != null)
                Destroy(_feedback.gameObject);
        }

        private RectTransform CreateRect(string name, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_root, false);

            foreach (System.Type component in components)
                go.AddComponent(component);

            return rect;
        }

        private bool IsGameplayVisible()
        {
            if (_cats == null)
                return false;

            foreach (UIPanel panel in _panels)
            {
                if (panel != null && panel.BlocksGameplay)
                    return false;
            }

            return true;
        }

        private bool CanShowHints() => TutorialActive == false && HintSettings.Enabled && IsGameplayVisible()
            && YandexSdk.IsPaused == false && Time.timeScale > 0;

        private bool IsInTransition()
        {
            foreach (Subscriber cat in _cats)
            {
                if (cat == null || cat.gameObject.activeInHierarchy == false)
                    continue;

                bool waitingAtBorder = cat.Parking.enabled && cat.Parking.IsAtBorderCell;
                bool enteringTrack = !cat.Parking.enabled && !cat.IsOnTrack && !cat.Sorter.IsFinished;
                if (cat.Sorter.IsSorting || waitingAtBorder || enteringTrack)
                    return true;
            }

            return false;
        }

        private Subscriber ChooseCat()
        {
            const int maximumSupportedCats = 63;

            if (_cats.Count > maximumSupportedCats)
                return null;

            var data = new HintCat[_cats.Count];
            ulong parked = 0;

            for (int i = 0; i < _cats.Count; i++)
            {
                Subscriber cat = _cats[i];
                if (cat == null)
                    continue;

                data[i] = new HintCat
                {
                    Color = (int)cat.Color,
                    Capacity = cat.SeatCount,
                    Right = cat.Passengers.RightPassengerCount,
                    Wrong = cat.Passengers.CopyWrongPassengerColors(),
                };

                if (cat.Parking.isActiveAndEnabled == false)
                    continue;

                parked |= 1UL << i;

                foreach (ParkingCar blocker in cat.Parking.GetBlockingCars())
                {
                    for (int b = 0; b < _cats.Count; b++)
                    {
                        if (_cats[b] != null && _cats[b].Parking == blocker)
                            data[i].Blockers |= 1UL << b;
                    }
                }
            }

            var active = new List<int>();

            foreach (Subscriber cat in TrackOrder)
            {
                if (cat != null && cat.gameObject.activeInHierarchy && cat.Sorter.IsFinished == false)
                {
                    for (int i = 0; i < _cats.Count; i++)
                    {
                        if (_cats[i] == cat)
                            active.Add(i);
                    }
                }
            }

            var stations = new CatHintPlanner.StationState[_stations.Count];

            for (int s = 0; s < _stations.Count; s++)
            {
                int count = _stations[s].PassengerCount;
                CatColor color = _stations[s].CatColor;
                stations[s] = new CatHintPlanner.StationState
                {
                    Color = (int)color,
                    Count = count,
                    Capacity = count + _stations[s].GetFreeSeats().Count,
                };
            }

            int index = new CatHintPlanner(data, _track.MaxCount).FindNext(parked, active.ToArray(), stations);

            return index >= 0 ? _cats[index] : null;
        }

        private int CalculateRevision()
        {
            const int hashMultiplier = 31;
            const int stationCountHashMultiplier = 10;

            unchecked
            {
                int value = _track.CurrentCount;

                for (int i = 0; i < _cats.Count; i++)
                {
                    Subscriber cat = _cats[i];
                    if (cat == null)
                        continue;

                    int activeFlag = cat.Parking.isActiveAndEnabled ? 1 : 0;
                    int movingFlag = cat.Parking.IsMoving || cat.Parking.IsAtBorderCell ? 1 : 0;

                    value = (value * hashMultiplier) + activeFlag;
                    value = (value * hashMultiplier) + movingFlag;
                    value = (value * hashMultiplier) + cat.Passengers.RightPassengerCount;

                    var passengers = cat.Passengers.WrongPassengers;
                    for (int j = 0; j < passengers.Count; j++)
                        value = (value * hashMultiplier) + (int)passengers[j].CatColor + 1;
                }

                for (int i = 0; i < _stations.Count; i++)
                {
                    Station station = _stations[i];
                    int count = station.PassengerCount;
                    CatColor color = station.CatColor;
                    value = (value * hashMultiplier) + (count * stationCountHashMultiplier) + (int)color;
                }

                return value;
            }
        }

        private void ShowFeedback(string text)
        {
            const float feedbackDurationSeconds = 2.5f;

            LocalizationBinder.Set(_feedback, text);
            _feedbackUntil = Time.unscaledTime + feedbackDurationSeconds;
            _feedback.gameObject.SetActive(true);
        }

        private void ClearHint()
        {
            _suggestion = null;

            if (_highlight != null)
                _highlight.gameObject.SetActive(false);
        }
    }
}
