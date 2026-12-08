using System.Collections.Generic;
using ShuffleCats.Stations;
using ShuffleCats.Utility;
using TMPro;
using UnityEngine;

namespace ShuffleCats.UI.UIHandlers
{
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler))]
    public class ResponsiveGameUI : MonoBehaviour
    {
        private readonly Dictionary<string, RectTransform> Rects = new();
        private readonly Dictionary<RectTransform, RectState> Original = new();
        private UnityEngine.UI.CanvasScaler _scaler;
        private CameraFitter _cameraFitter;
        private Station[] _stations;
        private int _width;
        private int _height;
        private Rect _safeArea;
        private TMP_Text _settingsTitle;
        private TMP_Text _shopTitle;
        private TMP_Text _shopTitleShadow;

        public RectTransform SafeRoot { get; private set; }

        public static void Attach(Canvas canvas)
        {
            if (canvas != null && canvas.GetComponent<ResponsiveGameUI>() == null)
                canvas.gameObject.AddComponent<ResponsiveGameUI>();
        }

        public static void StyleWindowTitle(
            TMP_Text title,
            TMP_Text settingsTitle,
            float windowWidth,
            bool shadow = false)
        {
            const int defaultFontSize = 42;
            const float referenceWindowWidth = 360f;
            const float minimumFontScale = 0.85f;
            const float maximumFontScale = 1.1f;
            const int minimumFontSize = 18;

            if (title == null)
                return;

            float settingsSize = defaultFontSize;

            if (settingsTitle != null)
            {
                title.font = settingsTitle.font;

                title.fontSharedMaterial = settingsTitle.font.material;
                title.fontStyle = settingsTitle.fontStyle;

                if (settingsTitle.enableAutoSizing)
                {
                    settingsSize = settingsTitle.fontSizeMax;
                }
                else
                {
                    settingsSize = settingsTitle.fontSize;
                }
            }

            if (shadow)
            {
                title.color = new Color32(72, 72, 72, 112);
            }
            else if (settingsTitle != null)
            {
                title.color = (Color32)settingsTitle.color;
            }
            else
            {
                title.color = new Color32(114, 194, 83, 255);
            }

            title.fontSizeMax = settingsSize * Mathf.Clamp(
                windowWidth / referenceWindowWidth,
                minimumFontScale,
                maximumFontScale);
            title.fontSizeMin = minimumFontSize;
            title.fontSize = title.fontSizeMax;
            title.enableAutoSizing = true;
            title.enableWordWrapping = false;
            title.alignment = TextAlignmentOptions.Center;
            title.raycastTarget = false;
        }

        public void RegisterLeaderboardButton(RectTransform button)
        {
            Rects["LeaderboardButton"] = button;
            Original[button] = new RectState(button);
            _width = _height = 0;
        }

        public void RegisterHintButton(RectTransform button)
        {
            Rects["HintButton"] = button;
            Original[button] = new RectState(button);

            _width = _height = 0;
        }

        public void UnregisterHintButton(RectTransform button)
        {
            Original.Remove(button);
            if (Get("HintButton") == button)
                Rects.Remove("HintButton");
        }

        public void RefreshLayout()
        {
            const int referenceWidth = 480;
            const int referenceHeight = 450;
            const int stackedHeaderWidth = 640;
            const int stackedTrackTop = 68;
            const int inlineTrackTop = 4;
            const int menuButtonSize = 60;
            const int maximumShopWidth = 500;
            const int maximumPortraitShopHeight = 600;
            const int maximumLandscapeShopHeight = 380;
            const int shopViewportPadding = 24;
            const int portraitShopVerticalPadding = 72;
            const int shopCloseButtonSize = 50;
            const int trackHudHeight = 76;
            const int portraitFooterHeight = 96;
            const float portraitVerticalAlignment = 0.15f;
            const float landscapeVerticalAlignment = 0.5f;

            _width = Screen.width;
            _height = Screen.height;
            _safeArea = Screen.safeArea;

            if (_width <= 0 || _height <= 0)
                return;

            Rect safe;

            if (_safeArea.width > 0 && _safeArea.height > 0)
            {
                safe = _safeArea;
            }
            else
            {
                safe = new Rect(0, 0, _width, _height);
            }

            bool portrait = safe.height > safe.width;

            foreach (var pair in Original)
                pair.Value.Restore(pair.Key);

            _scaler.referenceResolution = new Vector2(referenceWidth, referenceHeight);
            _scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

            SafeRoot.anchorMin = new Vector2(safe.xMin / _width, safe.yMin / _height);
            SafeRoot.anchorMax = new Vector2(safe.xMax / _width, safe.yMax / _height);
            SafeRoot.offsetMin = SafeRoot.offsetMax = Vector2.zero;

            float scale = Mathf.Min(
                _width / _scaler.referenceResolution.x,
                _height / _scaler.referenceResolution.y);
            float logicalWidth = safe.width / scale;
            float logicalHeight = safe.height / scale;
            bool stackedHeader = logicalWidth < stackedHeaderWidth;

            float trackTop;

            if (stackedHeader)
            {
                trackTop = stackedTrackTop;
            }
            else
            {
                trackTop = inlineTrackTop;
            }

            Place("LevelCounter", new Vector2(0, 1), new Vector2(100, -38), new Vector2(100, 100));
            Place(
                "WalletPanel/Total",
                new Vector2(1, 1),
                new Vector2(-12, -8),
                new Vector2(100, 100),
                new Vector2(1, 1));
            Place(
                "WalletPanel/Bonus",
                new Vector2(1, 1),
                new Vector2(-12, -8),
                new Vector2(100, 100),
                new Vector2(1, 1));
            Place(
                "CatsCounterPanel/Counter",
                new Vector2(0.5f, 1),
                new Vector2(0, -trackTop),
                new Vector2(100, 100),
                new Vector2(0.5f, 1));

            Stretch(Get("Options"));
            Stretch(Get("Shop"));
            Vector2 menuAnchor;

            if (portrait)
            {
                menuAnchor = Vector2.zero;
            }
            else
            {
                menuAnchor = new Vector2(0, 1);
            }

            Vector2 optionsPosition;

            if (portrait)
            {
                optionsPosition = new Vector2(20, 20);
            }
            else
            {
                optionsPosition = new Vector2(24, -90);
            }

            Vector2 shopPosition;

            if (portrait)
            {
                shopPosition = new Vector2(92, 20);
            }
            else
            {
                shopPosition = new Vector2(24, -164);
            }

            Vector2 menuSize = Vector2.one * menuButtonSize;
            Place("Options/OptionsButton", menuAnchor, optionsPosition, menuSize, menuAnchor);
            Place(
                "Options/OptionsButtonShadow",
                menuAnchor,
                optionsPosition + new Vector2(1, -2),
                menuSize,
                menuAnchor);
            Place("Shop/ShopButton", menuAnchor, shopPosition, menuSize, menuAnchor);
            Place("Shop/ShopButtonShadow", menuAnchor, shopPosition + new Vector2(1, -2), menuSize, menuAnchor);
            Vector2 hintAnchor;

            if (portrait)
            {
                hintAnchor = new Vector2(1, 0);
            }
            else
            {
                hintAnchor = new Vector2(0, 1);
            }

            Vector2 hintPosition;

            if (portrait)
            {
                hintPosition = new Vector2(-20, 20);
            }
            else
            {
                hintPosition = new Vector2(24, -238);
            }

            Place("HintButton", hintAnchor, hintPosition, menuSize, hintAnchor);
            Vector2 leaderboardAnchor;

            if (portrait)
            {
                leaderboardAnchor = Vector2.zero;
            }
            else
            {
                leaderboardAnchor = new Vector2(1, 1);
            }

            Vector2 leaderboardPosition;

            if (portrait)
            {
                leaderboardPosition = new Vector2(164, 20);
            }
            else
            {
                leaderboardPosition = new Vector2(-24, -112);
            }

            Place("LeaderboardButton", leaderboardAnchor, leaderboardPosition, menuSize, leaderboardAnchor);
            Place("OptionsPanel/CloseButton", Vector2.one * 0.5f, new Vector2(145, 177), new Vector2(50, 50));
            Place("OptionsPanel/CloseButtonShadow", Vector2.one * 0.5f, new Vector2(145, 174), new Vector2(50, 50));

            float shopWidth = Mathf.Min(maximumShopWidth, logicalWidth - shopViewportPadding);
            float shopHeight;

            if (portrait)
            {
                shopHeight = Mathf.Min(maximumPortraitShopHeight, logicalHeight - portraitShopVerticalPadding);
            }
            else
            {
                shopHeight = Mathf.Min(maximumLandscapeShopHeight, logicalHeight - shopViewportPadding);
            }

            LayoutShop(shopWidth, shopHeight, shopCloseButtonSize);

            Rect gameplay = safe;
            gameplay.yMax -= (trackTop + trackHudHeight) * scale;

            if (portrait)
            {
                gameplay.yMin += portraitFooterHeight * scale;
            }

            foreach (Station station in _stations)
            {
                if (station != null)
                    station.SetPortraitPresentation(portrait);
            }

            if (_cameraFitter != null)
            {
                Rect gameplayArea = new Rect(
                    gameplay.x / _width,
                    gameplay.y / _height,
                    gameplay.width / _width,
                    Mathf.Max(1, gameplay.height) / _height);
                float verticalAlignment;

                if (portrait)
                {
                    verticalAlignment = portraitVerticalAlignment;
                }
                else
                {
                    verticalAlignment = landscapeVerticalAlignment;
                }

                _cameraFitter.SetGameplayArea(gameplayArea, verticalAlignment);
            }
        }

        private static void StyleHudLayer(
            RectTransform rect,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            bool shadow,
            bool bonus)
        {
            const float bonusBorderWidth = 1.25f;
            const int defaultBorderWidth = 2;

            if (rect == null)
                return;

            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var card = LanguageCardGraphic.CreateWindowBackground(rect, shadow);
            card.Radius = size.y * 0.5f;

            if (shadow)
            {
                card.BorderWidth = 0;
            }
            else if (bonus)
            {
                card.BorderWidth = bonusBorderWidth;
            }
            else
            {
                card.BorderWidth = defaultBorderWidth;
            }

            if (bonus)
            {
                card.color = new Color32(240, 246, 229, 255);
                card.BorderColor = new Color32(163, 184, 139, 255);
            }

            card.SetVerticesDirty();
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
                return;

            rect.pivot = Vector2.one * 0.5f;
            UIRectFactory.Stretch(rect);
        }

        private void Awake()
        {
            _scaler = GetComponent<UnityEngine.UI.CanvasScaler>();

            if (Camera.main != null)
            {
                _cameraFitter = Camera.main.GetComponent<CameraFitter>();
            }
            else
            {
                _cameraFitter = null;
            }

            _stations = FindObjectsOfType<Station>(true);

            var children = new List<Transform>();

            foreach (Transform child in transform)
                children.Add(child);

            SafeRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            SafeRoot.SetParent(transform, false);
            Stretch(SafeRoot);

            foreach (Transform child in children)
                child.SetParent(SafeRoot, false);

            string[] paths =
            {
                "LevelCounter", "CatsCounterPanel/Counter", "WalletPanel/Total", "WalletPanel/Bonus",
                "Options", "Options/OptionsButton", "Options/OptionsButtonShadow",
                "Shop", "Shop/ShopButton", "Shop/ShopButtonShadow",
                "ShopPanel/BgImage", "ShopPanel/BgImageShadow", "ShopPanel/Title", "ShopPanel/TitleShadow",
                "ShopPanel/ShopIcon", "ShopPanel/ShopIconShadow", "ShopPanel/CloseButton",
                "ShopPanel/CloseButtonShadow",
                "ShopPanel/Scroll View", "ShopPanel/Scroll View/Viewport",
                "OptionsPanel/CloseButton", "OptionsPanel/CloseButtonShadow",
            };

            foreach (string path in paths)
            {
                var rect = SafeRoot.Find(path) as RectTransform;

                if (rect == null)
                    continue;

                Rects.Add(path, rect);
                Original.Add(rect, new RectState(rect));
            }

            StyleHudBadge("LevelCounter", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 44));
            StyleHudBadge(
                "CatsCounterPanel/Counter",
                new Vector2(0.5f, 1),
                new Vector2(0, -34.4f),
                new Vector2(218, 54));
            StyleHudBadge("WalletPanel/Total", Vector2.one, new Vector2(-95, -35), new Vector2(170, 44));
            StyleHudBadge("WalletPanel/Bonus", Vector2.one, new Vector2(-59, -75), new Vector2(96, 24), true);

            LanguageCardGraphic.CreateWindowBackground(Get("ShopPanel/BgImage"));
            LanguageCardGraphic.CreateWindowBackground(Get("ShopPanel/BgImageShadow"), true);

            foreach (string panel in new[] { "WinPanel", "LoosePanel", "LastLevelPanel" })
            {
                LanguageCardGraphic.CreateWindowBackground(SafeRoot.Find(panel + "/Bg-Image") as RectTransform);
                LanguageCardGraphic.CreateWindowBackground(
                    SafeRoot.Find(panel + "/Bg-ImageShadow") as RectTransform,
                    true);
            }

            _settingsTitle = SafeRoot.Find("OptionsPanel/Title")?.GetComponent<TMP_Text>();
            _shopTitle = Get("ShopPanel/Title")?.GetComponent<TMP_Text>();
            _shopTitleShadow = Get("ShopPanel/TitleShadow")?.GetComponent<TMP_Text>();

            foreach (string path in new[]
            {
                "LevelCounter", "CatsCounterPanel/Counter", "WalletPanel/Total",
                "WalletPanel/Bonus",
            })
            {
                var badge = Get(path);

                if (badge == null)
                    continue;

                foreach (var graphic in badge.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    graphic.raycastTarget = false;
            }
        }

        private void LateUpdate()
        {
            if (_width == Screen.width && _height == Screen.height && _safeArea == Screen.safeArea)
                return;

            RefreshLayout();
        }

        private void StyleHudBadge(
            string path,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            bool bonus = false)
        {
            var badge = Get(path);

            if (badge == null)
                return;

            var contour = badge.Find("BgIconContour")?.GetComponent<UnityEngine.UI.Image>();

            if (contour != null)
                contour.enabled = false;

            string backgroundName;

            if (bonus)
            {
                backgroundName = "BonusBgIconSecondary";
            }
            else
            {
                backgroundName = "BgIconPrimary";
            }

            StyleHudLayer(
                badge.Find(backgroundName) as RectTransform,
                anchor,
                position,
                size,
                false,
                bonus);

            if (bonus == false)
            {
                StyleHudLayer(
                    badge.Find("BgIconShadow") as RectTransform,
                    anchor,
                    position + new Vector2(0, -3),
                    size,
                    true,
                    false);
            }
        }

        private void LayoutShop(float width, float height, float closeSize)
        {
            const int minimumHeight = 280;
            const int headerInset = 32;
            const int titleHorizontalPadding = 144;
            const int titleHeight = 50;
            const int shadowOffset = 3;
            const int iconSize = 40;
            const int closeButtonRightInset = 36;
            const int scrollHorizontalPadding = 36;
            const int scrollVerticalOffset = 28;
            const int scrollVerticalPadding = 96;
            const int scrollSensitivity = 24;

            height = Mathf.Max(minimumHeight, height);
            Resize("ShopPanel/BgImage", new Vector2(width, height));
            Resize("ShopPanel/BgImageShadow", new Vector2(width, height));
            float top = (height * 0.5f) - headerInset;
            var titleSize = new Vector2(width - titleHorizontalPadding, titleHeight);
            Place("ShopPanel/Title", Vector2.one * 0.5f, new Vector2(0, top), titleSize);
            Place("ShopPanel/TitleShadow", Vector2.one * 0.5f, new Vector2(0, top - shadowOffset), titleSize);
            StyleWindowTitle(_shopTitle, _settingsTitle, width);
            StyleWindowTitle(_shopTitleShadow, _settingsTitle, width, true);
            Place(
                "ShopPanel/ShopIcon",
                Vector2.one * 0.5f,
                new Vector2((-width * 0.5f) + headerInset, top),
                new Vector2(iconSize, iconSize));
            Place(
                "ShopPanel/ShopIconShadow",
                Vector2.one * 0.5f,
                new Vector2(
                (-width * 0.5f) + headerInset,
                top - shadowOffset),
                new Vector2(iconSize, iconSize));
            Place(
                "ShopPanel/CloseButton",
                Vector2.one * 0.5f,
                new Vector2((width * 0.5f) - closeButtonRightInset, top),
                Vector2.one * closeSize);
            Place(
                "ShopPanel/CloseButtonShadow",
                Vector2.one * 0.5f,
                new Vector2((width * 0.5f) - closeButtonRightInset, top - shadowOffset),
                Vector2.one * closeSize);
            Place(
                "ShopPanel/Scroll View",
                Vector2.one * 0.5f,
                new Vector2(0, -scrollVerticalOffset),
                new Vector2(width - scrollHorizontalPadding, height - scrollVerticalPadding));
            var viewport = Get("ShopPanel/Scroll View/Viewport");
            Stretch(viewport);
            var scroll = Get("ShopPanel/Scroll View")?.GetComponent<UnityEngine.UI.ScrollRect>();

            if (scroll != null)
            {
                scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
                scroll.scrollSensitivity = scrollSensitivity;
                scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

                if (scroll.verticalScrollbar != null)
                {
                    var bar = (RectTransform)scroll.verticalScrollbar.transform;
                    bar.anchorMin = new Vector2(1, 0);
                    bar.anchorMax = Vector2.one;
                    bar.pivot = new Vector2(0, 0.5f);
                    bar.offsetMin = new Vector2(5, 4);
                    bar.offsetMax = new Vector2(11, -4);
                    scroll.verticalScrollbar.interactable = true;
                    var slidingArea = bar.Find("Sliding Area") as RectTransform;
                    Stretch(slidingArea);
                    Transform oldShadow;

                    if (slidingArea != null)
                    {
                        oldShadow = slidingArea.Find("HandleShadow");
                    }
                    else
                    {
                        oldShadow = null;
                    }

                    if (oldShadow != null)
                        oldShadow.gameObject.SetActive(false);

                    var track = bar.GetComponent<UnityEngine.UI.Image>();

                    if (track != null)
                    {
                        track.enabled = true;
                        track.sprite = null;
                        track.type = UnityEngine.UI.Image.Type.Simple;
                        track.color = new Color32(235, 219, 191, 255);
                    }

                    var handle = scroll.verticalScrollbar.handleRect;

                    if (handle != null)
                    {
                        handle.localScale = Vector3.one;
                        handle.sizeDelta = Vector2.zero;
                        handle.anchoredPosition = Vector2.zero;
                        var graphic = handle.GetComponent<UnityEngine.UI.Image>();

                        if (graphic != null)
                        {
                            graphic.enabled = true;
                            graphic.sprite = null;
                            graphic.type = UnityEngine.UI.Image.Type.Simple;
                            graphic.preserveAspect = false;
                            graphic.color = new Color32(190, 162, 122, 255);
                        }
                    }
                }
            }
        }

        private RectTransform Get(string path)
        {
            if (Rects.TryGetValue(path, out var rect))
            {
                return rect;
            }
            else
            {
                return null;
            }
        }

        private void Resize(string path, Vector2 size)
        {
            var rect = Get(path);

            if (rect != null)
                rect.sizeDelta = size;
        }

        private void Place(string path, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var rect = Get(path);

            if (rect == null)
                return;

            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private readonly struct RectState
        {
            private readonly Vector2 AnchorMin;
            private readonly Vector2 AnchorMax;
            private readonly Vector2 Pivot;
            private readonly Vector2 Position;
            private readonly Vector2 Size;

            public RectState(RectTransform rect)
            {
                AnchorMin = rect.anchorMin;
                AnchorMax = rect.anchorMax;
                Pivot = rect.pivot;
                Position = rect.anchoredPosition;
                Size = rect.sizeDelta;
            }

            public void Restore(RectTransform rect)
            {
                rect.anchorMin = AnchorMin;
                rect.anchorMax = AnchorMax;
                rect.pivot = Pivot;
                rect.anchoredPosition = Position;
                rect.sizeDelta = Size;
            }
        }
    }
}
