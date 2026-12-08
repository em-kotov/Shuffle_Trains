using System;
using System.Collections.Generic;
using ShuffleCats.Car.Input;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.Languages;
using ShuffleCats.LevelManagers.Tutorial;
using ShuffleCats.Sorting;
using ShuffleCats.Stations;
using ShuffleCats.Yandex;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShuffleCats.UI.UIHandlers
{
    [DefaultExecutionOrder(260)]
    public sealed class TutorialOverlay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private const int CardSideInset = 18;
        private const int CardTextPadding = CardSideInset * 2;

        private readonly ButtonClickBindings ClickBindings = new();
        private readonly Vector3[] Corners = new Vector3[4];
        private readonly List<SpriteRenderer> FocusSprites = new();
        private readonly List<SpriteRenderer[]> FocusGroups = new();
        private readonly List<Rect> Holes = new();
        private readonly Dictionary<Sprite, Vector2[]> Vertices = new();
        private Canvas _canvas;
        private Subscriber[] _cats;
        private RectTransform _root;
        private RectTransform _hand;
        private RectTransform _safeRoot;
        private TutorialSpotlightGraphic _spotlight;
        private TMP_Text _title;
        private TMP_Text _body;
        private TMP_Text _progress;
        private TMP_Text _skip;
        private TMP_Text _continueLabel;
        private UnityEngine.UI.Button _continueButton;
        private Subscriber _target;
        private RectTransform _focusUI;
        private UnityEngine.UI.Button _targetButton;
        private UnityEngine.UI.Button _pressedButton;
        private bool _pressed;
        private ClickDetector _pressedTarget;
        private int _pointerId;
        private int _releasedFrame = -1;
        private float _age;
        private bool _hasHole;
        private bool _handFromLeft;
        private bool _handSideways;
        private TutorialLesson _lesson;
        private object[] _bodyArguments;
        private int _total;
        private bool _layoutDirty = true;
        private Rect _layoutSafe;
        private string _layoutTitle;
        private string _layoutBody;
        private string _continueKey = "Continue tutorial";

        public event Action SkipRequested;

        public event Action ContinueRequested;

        public event Action TargetButtonClicking;

        public Func<bool> InteractionAllowed { private get; set; }

        public Rect SpotlightRect { get; private set; }

        public IReadOnlyList<Rect> SpotlightRects => Holes;

        public RectTransform Card { get; private set; }

        private bool CanInteract => InteractionAllowed?.Invoke() ?? (YandexSdk.IsPaused == false && Time.timeScale > 0);

        public static TutorialOverlay Create(Canvas canvas)
        {
            RectTransform root = CreateRect("TutorialOverlay", canvas.transform);
            UIRectFactory.Stretch(root);
            var overlay = root.gameObject.AddComponent<TutorialOverlay>();
            overlay.Build(canvas);
            return overlay;
        }

        public void ShowPending(string text)
        {
            ClearTarget();
            _continueKey = text;
            _continueButton.gameObject.SetActive(true);
            _continueButton.interactable = false;
            LocalizationBinder.Set(_continueLabel, text);
            _layoutDirty = true;
        }

        public void ClearTarget()
        {
            _target = null;
            _targetButton = null;
            _focusUI = null;
            FocusSprites.Clear();
            FocusGroups.Clear();
            _hasHole = false;
            _pressedTarget = null;
            _pressedButton = null;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pressed || CanTap(eventData) == false)
                return;

            _pressed = true;

            if (_target != null)
            {
                _pressedTarget = _target.Clicks;
            }
            else
            {
                _pressedTarget = null;
            }

            _pressedButton = _targetButton;
            _pointerId = eventData.pointerId;
            _releasedFrame = -1;

            if (_pressedTarget != null)
                _pressedTarget.OnPointerDown(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
                return;

            _releasedFrame = Time.frameCount;

            if (CanTap(eventData) == false)
            {
                _pressed = false;
                _pressedTarget = null;
                _pressedButton = null;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || _pressed == false)
                return;

            ClickDetector pressed = _pressedTarget;
            UnityEngine.UI.Button button = _pressedButton;
            _pressed = false;
            _pressedTarget = null;
            _pressedButton = null;

            if (CanTap(eventData) == false)
                return;

            if (pressed != null && _target != null && _target.Clicks == pressed)
            {
                pressed.OnPointerClick(eventData);
            }
            else if (button != null && button == _targetButton)
            {
                TargetButtonClicking?.Invoke();
                button.onClick.Invoke();
            }
            else if (_target == null && _targetButton == null)
            {
                ContinueRequested?.Invoke();
            }
        }

        internal void ShowTarget(Subscriber target, TutorialLesson lesson, int total)
        {
            ClearTarget();
            _target = target;
            FocusSprites.Add(target.CatSprite);
            _age = 0;
            _pressedTarget = null;
            _continueButton.gameObject.SetActive(false);
            _layoutDirty = true;
            SetText(lesson, total);
        }

        internal void ShowDeadlockLesson(
            Subscriber blue,
            IReadOnlyList<Subscriber> levelCats,
            IReadOnlyList<Station> levelStations,
            TutorialLesson lesson,
            int totalSteps)
        {
            var cats = new List<SpriteRenderer>();

            if (blue != null)
                cats.Add(blue.CatSprite);

            foreach (Subscriber cat in levelCats)
            {
                if (cat != null && cat.Color == CatColor.Green && cat.IsOnTrack)
                    cats.Add(cat.CatSprite);
            }

            var stations = new List<SpriteRenderer[]>();

            foreach (Station station in levelStations)
            {
                if (station != null && station.PassengerCount > 0)
                    stations.Add(station.GetComponentsInChildren<SpriteRenderer>());
            }

            ShowLesson(lesson, totalSteps, null, cats.ToArray(), stations.ToArray());
        }

        internal void ShowLesson(
            TutorialLesson lesson,
            int total,
            RectTransform focusUI = null,
            SpriteRenderer[] sprites = null,
            SpriteRenderer[][] groups = null,
            int? capacity = null)
        {
            ClearTarget();
            _continueButton.gameObject.SetActive(true);
            _continueButton.interactable = true;
            _continueKey = "Continue tutorial";
            _focusUI = focusUI;

            if (sprites != null)
                FocusSprites.AddRange(sprites);

            if (groups != null)
                FocusGroups.AddRange(groups);

            _layoutDirty = true;
            SetText(lesson, total, capacity);
        }

        internal void ShowButton(UnityEngine.UI.Button button, TutorialLesson lesson, int total)
        {
            ClearTarget();
            _targetButton = button;
            _focusUI = button.transform as RectTransform;
            _continueButton.gameObject.SetActive(false);
            _layoutDirty = true;
            SetText(lesson, total);
        }

        private static float CalculateOverlapArea(Rect a, Rect b) =>
            Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) *
            Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

        private static TMP_Text CreateLabel(string name, Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();

            if (font != null)
                text.font = font;

            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            RectTransform rect = UIRectFactory.Create(name, parent);
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void OnEnable()
        {
            ClickBindings.Enable();
            Localization.Changed += OnLanguageChanged;
            OnLanguageChanged();
        }

        private void OnDisable()
        {
            ClickBindings.Disable();
            Localization.Changed -= OnLanguageChanged;
            _pressed = false;
            _pressedTarget = null;
            _pressedButton = null;
        }

        private void LateUpdate()
        {
            const int focusPadding = 6;
            const float handBounceAmplitude = 7f;
            const float handAnimationFrequency = 5f;
            const int handVerticalOffset = 10;
            const int handHorizontalOffset = 12;
            const float handBaseScale = 0.86f;
            const float handScalePulse = 0.04f;
            const int sidewaysHandAngleDegrees = 90;
            const int uprightHandAngleDegrees = 18;

            if (_canvas == null)
                return;

            if (_releasedFrame >= 0 && _releasedFrame <= Time.frameCount)
            {
                _pressed = false;
                _pressedTarget = null;
                _pressedButton = null;
            }

            _age += Time.unscaledDeltaTime;
            Rect safe = GetSafeRect();
            Holes.Clear();

            if (_focusUI != null && _focusUI.gameObject.activeInHierarchy)
            {
                _focusUI.GetWorldCorners(Corners);
                Vector2 min = _root.InverseTransformPoint(Corners[0]), max = _root.InverseTransformPoint(Corners[2]);
                Holes.Add(Rect.MinMaxRect(
                    min.x - focusPadding,
                    min.y - focusPadding,
                    max.x + focusPadding,
                    max.y + focusPadding));
            }

            foreach (SpriteRenderer renderer in FocusSprites)
            {
                if (TryGetSpriteRect(renderer, out Rect bounds))
                    Holes.Add(bounds);
            }

            foreach (SpriteRenderer[] group in FocusGroups)
            {
                Rect combined = default;
                bool found = false;

                foreach (SpriteRenderer renderer in group)
                {
                    if (TryGetSpriteRect(renderer, out Rect bounds) == false)
                        continue;

                    if (found)
                    {
                        combined = Rect.MinMaxRect(
                            Mathf.Min(combined.xMin, bounds.xMin),
                            Mathf.Min(combined.yMin, bounds.yMin),
                            Mathf.Max(combined.xMax, bounds.xMax),
                            Mathf.Max(combined.yMax, bounds.yMax));
                    }
                    else
                    {
                        combined = bounds;
                    }

                    found = true;
                }

                if (found)
                    Holes.Add(combined);
            }

            if (_layoutDirty || safe != _layoutSafe)
            {
                _layoutSafe = safe;
                _layoutDirty = false;
                _layoutTitle = null;
            }

            if (_layoutTitle != _title.text || _layoutBody != _body.text)
            {
                _layoutTitle = _title.text;
                _layoutBody = _body.text;
                LayoutCard(safe);
            }

            _hasHole = Holes.Count > 0;

            if (_hasHole)
            {
                SpotlightRect = Holes[0];
            }
            else
            {
                SpotlightRect = default;
            }

            _spotlight.SetHoles(Holes);
            _hand.gameObject.SetActive(_hasHole);

            if (_hasHole)
            {
                float bounce = handBounceAmplitude * (0.5f + (0.5f * Mathf.Sin(_age * handAnimationFrequency)));
                float side;

                if (_handFromLeft)
                {
                    side = -1;
                }
                else
                {
                    side = 1;
                }

                float handHeight;

                if (_handSideways)
                {
                    handHeight = 0;
                }
                else
                {
                    handHeight = -handVerticalOffset - bounce;
                }

                _hand.anchoredPosition = SpotlightRect.center + new Vector2(
                    side * (handHorizontalOffset + bounce),
                    handHeight);
                _hand.localScale = new Vector3(
                    side,
                    1,
                    1) * (handBaseScale + (handScalePulse * Mathf.Sin(_age * handAnimationFrequency)));
                float handAngle;

                if (_handSideways)
                {
                    handAngle = sidewaysHandAngleDegrees;
                }
                else
                {
                    handAngle = uprightHandAngleDegrees;
                }

                _hand.localRotation = Quaternion.Euler(0, 0, side * handAngle);
            }
        }

        private void Build(Canvas canvas)
        {
            const int cardCornerRadius = 18;
            const int cardBorderWidth = 2;
            const int bodyLineSpacing = 3;
            const int buttonCornerRadius = 10;

            _canvas = canvas;
            _cats = FindObjectsOfType<Subscriber>();
            _root = (RectTransform)transform;
            _safeRoot = canvas.GetComponent<ResponsiveGameUI>()?.SafeRoot ?? (RectTransform)canvas.transform;
            _spotlight = gameObject.AddComponent<TutorialSpotlightGraphic>();
            _spotlight.raycastTarget = true;

            _hand = CreateRect("AnimatedHand", transform);
            _hand.sizeDelta = new Vector2(80, 95);
            _hand.pivot = new Vector2(0, 1);
            _hand.gameObject.AddComponent<TutorialHandGraphic>().raycastTarget = false;

            Card = CreateRect("Instruction", transform);
            var background = Card.gameObject.AddComponent<LanguageCardGraphic>();
            background.Radius = cardCornerRadius;
            background.BorderWidth = cardBorderWidth;
            background.BorderColor = new Color32(196, 161, 104, 255);
            background.color = new Color32(255, 247, 228, 255);
            background.raycastTarget = true;

            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/Eno Black SDF");
            _progress = CreateLabel("Progress", Card, font, 13, new Color32(143, 104, 64, 255));
            _progress.alignment = TextAlignmentOptions.MidlineLeft;
            _title = CreateLabel("Title", Card, font, 22, new Color32(82, 57, 43, 255));
            _body = CreateLabel("Explanation", Card, font, 18, new Color32(94, 70, 52, 255));
            _body.lineSpacing = bodyLineSpacing;

            RectTransform skipRect = CreateRect("Skip", Card);
            var skipBackground = skipRect.gameObject.AddComponent<LanguageCardGraphic>();
            skipBackground.color = new Color32(242, 229, 202, 255);
            skipBackground.BorderWidth = 0;
            skipBackground.Radius = buttonCornerRadius;
            var skipButton = skipRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            skipButton.targetGraphic = skipBackground;
            ClickBindings.Add(
                skipButton,
                () =>
            {
                if (CanInteract)
                    SkipRequested?.Invoke();
            });
            _skip = CreateLabel("Label", skipRect, font, 13, new Color32(118, 89, 64, 255));
            _skip.alignment = TextAlignmentOptions.Center;
            UIRectFactory.Stretch(_skip.rectTransform);

            skipButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            RectTransform continueRect = CreateRect("Continue", Card);
            var continueBackground = continueRect.gameObject.AddComponent<LanguageCardGraphic>();
            continueBackground.color = new Color32(246, 201, 111, 255);
            continueBackground.BorderWidth = 0;
            continueBackground.Radius = buttonCornerRadius;
            _continueButton = continueRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            _continueButton.targetGraphic = continueBackground;
            _continueButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            ClickBindings.Add(
                _continueButton,
                () =>
            {
                if (_continueButton.interactable && CanInteract)
                    ContinueRequested?.Invoke();
            });
            _continueLabel = CreateLabel("Label", continueRect, font, 17, new Color32(82, 57, 43, 255));
            _continueLabel.alignment = TextAlignmentOptions.Center;
            UIRectFactory.Stretch(_continueLabel.rectTransform);
            continueRect.gameObject.SetActive(false);
        }

        private void SetText(TutorialLesson lesson, int total, int? capacity = null)
        {
            _lesson = lesson;
            _bodyArguments = capacity.HasValue ? new object[] { capacity.Value } : Array.Empty<object>();
            _total = total;
            OnLanguageChanged();
        }

        private void OnLanguageChanged()
        {
            if (_title == null || string.IsNullOrEmpty(_lesson.Title))
                return;

            LocalizationBinder.Set(_title, _lesson.Title);
            LocalizationBinder.Set(_body, _lesson.Body, _bodyArguments);
            LocalizationBinder.Set(_progress, "LEARN TO PLAY  {0}/{1}", _lesson.Step, _total);
            LocalizationBinder.Set(_skip, "Skip tutorial");
            LocalizationBinder.Set(_continueLabel, _continueKey);
            _title.enableAutoSizing = false;
            _body.enableAutoSizing = false;
        }

        private Camera GetUICamera()
        {
            if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;

            return _canvas.worldCamera;
        }

        private bool TryGetSpriteRect(SpriteRenderer renderer, out Rect result)
        {
            const int highlightPadding = 9;

            result = default;
            Camera camera = Camera.main;

            if (renderer == null || renderer.gameObject.activeInHierarchy == false || camera == null
                || renderer.sprite == null || renderer.enabled == false)
                return false;

            if (Vertices.TryGetValue(renderer.sprite, out Vector2[] vertices) == false)
            {
                vertices = renderer.sprite.vertices;
                Vertices.Add(renderer.sprite, vertices);
            }

            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;

            foreach (Vector2 vertex in vertices)
            {
                float pointX;

                if (renderer.flipX)
                {
                    pointX = -vertex.x;
                }
                else
                {
                    pointX = vertex.x;
                }

                float pointY;

                if (renderer.flipY)
                {
                    pointY = -vertex.y;
                }
                else
                {
                    pointY = vertex.y;
                }

                Vector3 point = new Vector3(pointX, pointY);
                Vector3 screen = camera.WorldToScreenPoint(renderer.transform.TransformPoint(point));

                if (screen.z <= 0)
                    return false;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _root,
                    screen,
                    GetUICamera(),
                    out Vector2 local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            min -= Vector2.one * highlightPadding;
            max += Vector2.one * highlightPadding;
            Rect bounds = _root.rect;
            result = Rect.MinMaxRect(
                Mathf.Max(bounds.xMin, min.x),
                Mathf.Max(bounds.yMin, min.y),
                Mathf.Min(bounds.xMax, max.x),
                Mathf.Min(bounds.yMax, max.y));
            return result.width > 0 && result.height > 0;
        }

        private Rect GetSafeRect()
        {
            const int safeAreaPadding = 14;

            _safeRoot.GetWorldCorners(Corners);
            Vector2 min = _root.InverseTransformPoint(Corners[0]);
            Vector2 max = _root.InverseTransformPoint(Corners[2]);
            return Rect.MinMaxRect(
                min.x + safeAreaPadding,
                min.y + safeAreaPadding,
                max.x - safeAreaPadding,
                max.y - safeAreaPadding);
        }

        private void LayoutCard(Rect safe)
        {
            const int progressTop = 12;
            const int progressRightReserve = 150;
            const int progressHeight = 28;
            const int skipRightOffset = 122;
            const int skipTop = 10;
            const int skipWidth = 108;
            const int skipHeight = 32;
            const int titleTop = 46;
            const int titleBodyGap = 4;
            const int continueBottomInset = 14;
            const int continueHeight = 36;
            const int sidewaysHandThreshold = 90;
            const int handBoundsWidth = 120;
            const int handBoundsHeight = 140;
            const int handBoundsVerticalOffset = 120;

            Rect placement = FindCardPlacement(safe);
            float width = placement.width;
            float bodyHeight = _body.GetPreferredValues(_body.text, width - CardTextPadding, 0).y;
            float titleHeight = _title.GetPreferredValues(_title.text, width - CardTextPadding, 0).y;
            float height = placement.height;
            Card.sizeDelta = placement.size;
            Card.anchoredPosition = placement.center;
            float textWidth = width - CardTextPadding;
            Place(
                _progress.rectTransform,
                new Vector2(CardSideInset, -progressTop),
                new Vector2(width - progressRightReserve, progressHeight));
            Place(
                _skip.transform.parent as RectTransform,
                new Vector2(width - skipRightOffset, -skipTop),
                new Vector2(skipWidth, skipHeight));
            Place(_title.rectTransform, new Vector2(CardSideInset, -titleTop), new Vector2(textWidth, titleHeight));
            Place(
                _body.rectTransform,
                new Vector2(CardSideInset, -titleTop - titleBodyGap - titleHeight),
                new Vector2(textWidth, bodyHeight));
            Place(
                (RectTransform)_continueButton.transform,
                new Vector2(CardSideInset, -height + continueBottomInset + continueHeight),
                new Vector2(textWidth, continueHeight));

            if (Holes.Count > 0)
            {
                Vector2 focus = Holes[0].center;
                var right = new Rect(
                    focus + new Vector2(0, -handBoundsVerticalOffset),
                    new Vector2(handBoundsWidth, handBoundsHeight));
                var left = new Rect(
                    focus + new Vector2(-handBoundsWidth, -handBoundsVerticalOffset),
                    new Vector2(handBoundsWidth, handBoundsHeight));
                float rightCost = (right.width * right.height) - CalculateOverlapArea(right, _root.rect);
                float leftCost = (left.width * left.height) - CalculateOverlapArea(left, _root.rect);

                for (int i = 1; i < Holes.Count; i++)
                {
                    rightCost += CalculateOverlapArea(right, Holes[i]);
                    leftCost += CalculateOverlapArea(left, Holes[i]);
                }

                _handFromLeft = leftCost < rightCost;

                _handSideways = _focusUI != null && focus.y - _root.rect.yMin < sidewaysHandThreshold;
            }
        }

        private Rect FindCardPlacement(Rect safe)
        {
            const int maximumCardWidth = 520;
            const int wideCardWidth = 440;
            const int mediumCardWidth = 360;
            const int compactCardWidth = 278;
            const int minimumCardWidth = 240;
            const int headerPadding = 64;
            const int continueFooterHeight = 48;
            const float widthPenaltyWeight = 0.08f;
            const int verticalPositionPenaltyWeight = 10;
            const int focusOverlapPenaltyWeight = 1000;
            const int catOverlapPenaltyWeight = 30;

            const float gap = 12;
            float widest = Mathf.Min(maximumCardWidth, safe.width);
            Rect best = default;
            float bestScore = float.PositiveInfinity;
            var cats = new List<Rect>();

            foreach (Subscriber cat in _cats)
            {
                if (cat != null && cat.Parking.isActiveAndEnabled && cat.Parking.IsAtBorderCell == false &&
                    TryGetSpriteRect(cat.CatSprite, out Rect bounds))
                    cats.Add(bounds);
            }

            foreach (float requestedWidth in new[]
            {
                widest, wideCardWidth, mediumCardWidth, compactCardWidth,
                minimumCardWidth,
            })
            {
                float width = Mathf.Min(widest, requestedWidth);
                float height = headerPadding + _title.GetPreferredValues(
                    _title.text,
                    width - CardTextPadding,
                    0).y
                    + _body.GetPreferredValues(_body.text, width - CardTextPadding, 0).y;
                float footerHeight;

                if (_continueButton.gameObject.activeSelf)
                {
                    footerHeight = continueFooterHeight;
                }
                else
                {
                    footerHeight = 0;
                }

                height += footerHeight;

                if (height > safe.height)
                    continue;

                var xs = new List<float> { safe.center.x - (width * 0.5f), safe.xMin, safe.xMax - width };
                var ys = new List<float> { safe.yMin, safe.yMax - height, safe.center.y - (height * 0.5f) };

                foreach (Rect hole in Holes)
                {
                    xs.Add(Mathf.Clamp(hole.xMin - gap - width, safe.xMin, safe.xMax - width));
                    xs.Add(Mathf.Clamp(hole.xMax + gap, safe.xMin, safe.xMax - width));
                    ys.Add(Mathf.Clamp(hole.yMin - gap - height, safe.yMin, safe.yMax - height));
                    ys.Add(Mathf.Clamp(hole.yMax + gap, safe.yMin, safe.yMax - height));
                }

                foreach (float y in ys)
                {
                    foreach (float x in xs)
                    {
                        var card = new Rect(x, y, width, height);
                        var padded = new Rect(x - gap, y - gap, width + (gap * 2), height + (gap * 2));
                        float score = ((widest - width) * widthPenaltyWeight)
                            + ((y - safe.yMin) / safe.height * verticalPositionPenaltyWeight)
                            + (Mathf.Abs(card.center.x - safe.center.x) / safe.width);

                        foreach (Rect hole in Holes)
                            score += CalculateOverlapArea(padded, hole) * focusOverlapPenaltyWeight;

                        foreach (Rect cat in cats)
                        {
                            float coveredFraction = CalculateOverlapArea(card, cat) / (cat.width * cat.height);
                            score += coveredFraction * catOverlapPenaltyWeight;
                        }

                        if (score >= bestScore)
                            continue;

                        bestScore = score;
                        best = card;
                    }
                }
            }

            return best;
        }

        private bool CanTap(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _hasHole == false || CanInteract == false)
                return false;

            if (_target != null && _target.Clicks.InteractionAllowed == false)
                return false;

            if (_targetButton != null && _targetButton.IsInteractable() == false)
                return false;

            if (_target == null && _targetButton == null
                && (_continueButton.gameObject.activeSelf == false || _continueButton.interactable == false))
                return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _root,
                data.position,
                GetUICamera(),
                out Vector2 local);

            foreach (Rect hole in Holes)
            {
                if (TutorialSpotlightGraphic.Contains(hole, local))
                    return true;
            }

            return false;
        }
    }
}
