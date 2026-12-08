using System;
using System.Collections.Generic;
using ShuffleCats.Languages;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace ShuffleCats.UI.UIHandlers
{
    public sealed class LanguageSelectorUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(92, 62, 47, 255);

        private readonly ButtonClickBindings ClickBindings = new();
        private readonly List<(string Code, LanguageCardGraphic Face, GameObject Check)> Cards = new();
        private TMP_FontAsset _font;

        public static void Attach(Transform panel, Action playClick)
        {
            if (panel == null || panel.Find("LanguageSelector") != null)
                return;

            var root = UIRectFactory.CreateCentered(
                "LanguageSelector",
                panel,
                new Vector2(0, -59),
                new Vector2(310, 102));
            root.gameObject.AddComponent<LanguageSelectorUI>().Build(panel, playClick);
        }

        private static void Move(Transform panel, string name, float amount)
        {
            if (panel.Find(name) is RectTransform rect)
                rect.anchoredPosition += Vector2.up * amount;
        }

        private static void Resize(Transform panel, string name, Vector2 size)
        {
            if (panel.Find(name) is RectTransform rect)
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
        }

        private void Build(Transform panel, Action playClick)
        {
            const int cardSpacing = 74;
            const int rowWidth = 296;
            const int cardY = -15;
            const int settingsContentOffset = 40;
            const int restartShadowVerticalOffset = 153;
            const int restartVerticalOffset = 150;
            const int labelFontSize = 17;
            const int languageNameVerticalOffset = 17;
            const int checkmarkSize = 17;

            _font = Resources.Load<TMP_FontAsset>("Fonts/Eno Black SDF");

            Resize(panel, "BgImage", new Vector2(360, 420));
            Resize(panel, "BgImageShadow", new Vector2(360, 420));
            LanguageCardGraphic.CreateWindowBackground(panel.Find("BgImage") as RectTransform);
            LanguageCardGraphic.CreateWindowBackground(panel.Find("BgImageShadow") as RectTransform, true);
            Move(panel, "Title", settingsContentOffset);
            Move(panel, "TitleShadow", settingsContentOffset);
            Move(panel, "SettingsIcon", settingsContentOffset);
            Move(panel, "SettingsIconShadow", settingsContentOffset);
            Move(panel, "MusicToggle", settingsContentOffset);
            Move(panel, "MusicSlider", settingsContentOffset);
            Move(panel, "SfxToggle", settingsContentOffset);
            Move(panel, "SoundSlider", settingsContentOffset);

            foreach (string name in new[] { "RestartButton", "RestartButtonShadow" })
            {
                var rect = panel.Find(name) as RectTransform;

                if (rect == null)
                    continue;

                rect.sizeDelta = new Vector2(56, 56);
                float verticalPosition;

                if (name.EndsWith("Shadow"))
                {
                    verticalPosition = -restartShadowVerticalOffset;
                }
                else
                {
                    verticalPosition = -restartVerticalOffset;
                }

                rect.anchoredPosition = new Vector2(0, verticalPosition);

                foreach (TMP_Text text in rect.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.rectTransform.anchoredPosition = new Vector2(0, -39);
                    text.rectTransform.sizeDelta = new Vector2(220, 27);
                    text.fontSize = labelFontSize;
                    text.margin = Vector4.zero;
                    text.color = Ink;
                    text.enableWordWrapping = false;
                }
            }

            var backing = UIRectFactory.CreateCentered("Inset", transform, Vector2.zero, new Vector2(310, 102));
            CreateCard(backing, new Color32(249, 235, 208, 255)).Radius = 12;
            var title = CreateLabel(
                "Title",
                transform,
                "LANGUAGE",
                new Vector2(0, 32),
                new Vector2(280, 24),
                labelFontSize);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            LocalizationBinder.Set(title, "LANGUAGE");

            var locales = LocalizationSettings.AvailableLocales.Locales;
            int cardCount = locales.Count + 1;
            float spacing = Mathf.Min(cardSpacing, (float)rowWidth / cardCount);
            for (int i = 0; i < cardCount; i++)
            {
                var locale = i == 0 ? null : locales[i - 1];
                string code = locale == null ? Localization.Auto : locale.Identifier.Code;
                var position = new Vector2((i - ((cardCount - 1) * 0.5f)) * spacing, cardY);
                var rect = UIRectFactory.CreateCentered(code, transform, position, new Vector2(64, 58));
                rect.localScale = Vector3.one * (spacing / cardSpacing);
                LanguageCardGraphic.AddShadow(rect);
                var face = CreateCard(rect, new Color32(255, 247, 229, 255), true);
                var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = face;
                var colors = button.colors;
                colors.highlightedColor = new Color(1, 0.96f, 0.84f);
                colors.pressedColor = new Color(0.84f, 0.9f, 0.73f);
                button.colors = colors;
                ClickBindings.Add(
                    button,
                    () =>
                {
                    playClick();
                    Localization.Select(code);
                });

                if (code == Localization.Auto)
                {
                    var auto = CreateLabel("Auto", rect, "AUTO", Vector2.zero, new Vector2(56, 34), 20);
                    LocalizationBinder.Set(auto, "AUTO");
                }
                else
                {
                    var flag = UIRectFactory.CreateCentered("Flag", rect, new Vector2(0, 8), new Vector2(43.5f, 29));
                    flag.gameObject.AddComponent<LanguageFlagGraphic>().Code = code;
                    flag.GetComponent<LanguageFlagGraphic>().raycastTarget = false;
                    var culture = locale.Identifier.CultureInfo;
                    string name = culture == null
                        ? locale.LocaleName
                        : culture.TextInfo.ToTitleCase(culture.NativeName);
                    CreateLabel(
                        "Name",
                        rect,
                        name,
                        new Vector2(0, -languageNameVerticalOffset),
                        new Vector2(60, 18),
                        12);
                }

                var check = UIRectFactory.CreateCentered(
                    "Selected",
                    rect,
                    new Vector2(24, 23),
                    new Vector2(checkmarkSize, checkmarkSize));
                var checkSprite = panel.Find("MusicToggle/Background/Checkmark")?.GetComponent<UnityEngine.UI.Image>();
                var checkImage = check.gameObject.AddComponent<UnityEngine.UI.Image>();

                if (checkSprite != null)
                {
                    checkImage.sprite = checkSprite.sprite;
                }
                else
                {
                    checkImage.sprite = null;
                }

                checkImage.color = new Color32(76, 125, 62, 255);
                checkImage.raycastTarget = false;
                Cards.Add((code, face, check.gameObject));
            }

            OnLanguageChanged();
        }

        private void OnLanguageChanged()
        {
            string preference = Localization.Preference;
            foreach (var card in Cards)
            {
                bool selected = preference == card.Code;

                if (selected)
                {
                    card.Face.color = new Color32(214, 232, 176, 255);
                }
                else
                {
                    card.Face.color = new Color32(255, 247, 229, 255);
                }

                if (selected)
                {
                    card.Face.BorderColor = new Color32(108, 150, 81, 255);
                }
                else
                {
                    card.Face.BorderColor = new Color32(190, 162, 122, 255);
                }

                card.Face.SetVerticesDirty();
                card.Check.SetActive(selected);
            }
        }

        private LanguageCardGraphic CreateCard(RectTransform rect, Color color, bool interactive = false)
        {
            var image = rect.gameObject.AddComponent<LanguageCardGraphic>();
            image.color = color;
            image.raycastTarget = interactive;
            return image;
        }

        private TMP_Text CreateLabel(
            string name,
            Transform parent,
            string text,
            Vector2 position,
            Vector2 size,
            float fontSize)
        {
            var label = UIRectFactory.CreateCentered(
                name,
                parent,
                position,
                size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = Ink;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            return label;
        }
    }
}
