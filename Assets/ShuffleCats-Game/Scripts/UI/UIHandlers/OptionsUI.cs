using ShuffleCats.Audio;
using ShuffleCats.GameManagers;
using ShuffleCats.Languages;
using ShuffleCats.Yandex;
using UnityEngine;
using UnityEngine.UI;

namespace ShuffleCats.UI.UIHandlers
{
    public class OptionsUI : UIPanel
    {
        [SerializeField] private Button _optionsButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Toggle _musicToggle;
        [SerializeField] private Toggle _sfxToggle;
        [SerializeField] private UnityEngine.UI.Slider _musicSlider;
        [SerializeField] private UnityEngine.UI.Slider _sfxSlider;

        private TMPro.TMP_Text _musicVolumeLabel;
        private TMPro.TMP_Text _sfxVolumeLabel;
        private UnityEngine.UI.Toggle _hintsToggle;
        private HintLampGraphic _hintsLamp;

        public UnityEngine.UI.Button OpenButton => _optionsButton;

        public UnityEngine.UI.Button RestartButton => _restartButton;

        private static void UpdateVolumeLabel(TMPro.TMP_Text label, float value)
        {
            const float percentScale = 100f;

            if (label == null)
                return;

            int percent = Mathf.RoundToInt(value * percentScale);
            label.text = $"{percent}%";
        }

        private static void OnRestartClicked() => Restarter.ReloadScene();

        private void Awake()
        {
            Transform panel = _closeButton.transform.parent;
            LanguageSelectorUI.Attach(panel, OnButtonClicked);
            BuildHintsControl(panel);

            if (_musicSlider == null)
                _musicSlider = panel.Find("MusicSlider")?.GetComponent<UnityEngine.UI.Slider>();

            if (_sfxSlider == null)
                _sfxSlider = panel.Find("SoundSlider")?.GetComponent<UnityEngine.UI.Slider>();

            if (_musicSlider != null)
                _musicVolumeLabel = _musicSlider.GetComponentInChildren<TMPro.TMP_Text>(true);

            if (_sfxSlider != null)
                _sfxVolumeLabel = _sfxSlider.GetComponentInChildren<TMPro.TMP_Text>(true);
        }

        private void OnEnable()
        {
            HintSettings.Changed += OnHintSettingsChanged;
            _optionsButton.onClick.AddListener(OnOpenClicked);
            _closeButton.onClick.AddListener(OnCloseClicked);
            _restartButton.onClick.AddListener(OnRestartClicked);

            _optionsButton.onClick.AddListener(OnButtonClicked);
            _closeButton.onClick.AddListener(OnButtonClicked);
            _restartButton.onClick.AddListener(OnButtonClicked);

            if (_musicToggle != null)
            {
                _musicToggle.onValueChanged.AddListener(OnMusicChanged);
            }

            if (_sfxToggle != null)
            {
                _sfxToggle.onValueChanged.AddListener(OnSfxChanged);
            }

            if (_musicSlider != null)
                _musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

            if (_sfxSlider != null)
                _sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

            if (_hintsToggle != null)
                _hintsToggle.onValueChanged.AddListener(OnHintsChanged);

            SyncControls();
            OnCloseClicked();
        }

        private void OnDisable()
        {
            HintSettings.Changed -= OnHintSettingsChanged;
            _optionsButton.onClick.RemoveListener(OnOpenClicked);
            _closeButton.onClick.RemoveListener(OnCloseClicked);
            _restartButton.onClick.RemoveListener(OnRestartClicked);

            _optionsButton.onClick.RemoveListener(OnButtonClicked);
            _closeButton.onClick.RemoveListener(OnButtonClicked);
            _restartButton.onClick.RemoveListener(OnButtonClicked);

            if (_musicToggle != null)
            {
                _musicToggle.onValueChanged.RemoveListener(OnMusicChanged);
            }

            if (_sfxToggle != null)
            {
                _sfxToggle.onValueChanged.RemoveListener(OnSfxChanged);
            }

            if (_musicSlider != null)
                _musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);

            if (_sfxSlider != null)
                _sfxSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);

            if (_hintsToggle != null)
                _hintsToggle.onValueChanged.RemoveListener(OnHintsChanged);

            YandexSdk.SetOptionsOpen(false);
        }

        private void OnOpenClicked()
        {
            _optionsButton.interactable = false;
            SyncControls();
            Show();
            YandexSdk.SetOptionsOpen(true);
        }

        private void OnCloseClicked()
        {
            Hide();
            _optionsButton.interactable = true;
            YandexSdk.SetOptionsOpen(false);
        }

        private void OnHintSettingsChanged()
        {
            if (_hintsToggle != null)
                _hintsToggle.SetIsOnWithoutNotify(HintSettings.Enabled);

            RefreshHintsLamp();
        }

        private void SyncControls()
        {
            OnHintSettingsChanged();
            IGameAudio audio = GameAudio;

            if (audio == null)
            {
                return;
            }

            if (_musicToggle != null)
            {
                _musicToggle.SetIsOnWithoutNotify(audio.MusicOn);
            }

            if (_sfxToggle != null)
            {
                _sfxToggle.SetIsOnWithoutNotify(audio.SfxOn);
            }

            if (_musicSlider != null)
                _musicSlider.SetValueWithoutNotify(audio.MusicVolume);

            if (_sfxSlider != null)
                _sfxSlider.SetValueWithoutNotify(audio.SfxVolume);

            UpdateVolumeLabel(_musicVolumeLabel, audio.MusicVolume);
            UpdateVolumeLabel(_sfxVolumeLabel, audio.SfxVolume);
        }

        private void BuildHintsControl(Transform panel)
        {
            const int checkboxSize = 18;
            const int labelFontSize = 17;

            Toggle source;

            if (_musicToggle != null)
            {
                source = _musicToggle;
            }
            else
            {
                source = _sfxToggle;
            }

            if (source == null)
                return;

            RectTransform root = UIRectFactory.CreateCentered(
                "HintsToggle",
                panel,
                new Vector2(-112, -155),
                new Vector2(112, 86));
            var hitArea = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            hitArea.color = Color.clear;
            _hintsToggle = root.gameObject.AddComponent<UnityEngine.UI.Toggle>();
            _hintsToggle.colors = source.colors;

            RectTransform lamp = UIRectFactory.CreateCentered("Lamp", root, new Vector2(0, 5), Vector2.one * 56);
            _hintsLamp = lamp.gameObject.AddComponent<HintLampGraphic>();
            _hintsLamp.raycastTarget = false;
            RefreshHintsLamp();

            RectTransform box = UIRectFactory.CreateCentered(
                "Background",
                root,
                new Vector2(23, 23),
                Vector2.one * checkboxSize);
            var background = box.gameObject.AddComponent<UnityEngine.UI.Image>();

            if (source.targetGraphic is UnityEngine.UI.Image sourceBackground)
            {
                background.sprite = sourceBackground.sprite;
                background.type = sourceBackground.type;
                background.color = sourceBackground.color;
            }

            background.raycastTarget = false;
            RectTransform check = UIRectFactory.CreateCentered(
                "Checkmark",
                box,
                Vector2.zero,
                Vector2.one * checkboxSize);
            var checkmark = check.gameObject.AddComponent<UnityEngine.UI.Image>();

            if (source.graphic is UnityEngine.UI.Image sourceCheck)
            {
                checkmark.sprite = sourceCheck.sprite;
                checkmark.color = sourceCheck.color;
            }

            checkmark.raycastTarget = false;
            _hintsToggle.targetGraphic = background;
            _hintsToggle.graphic = checkmark;
            _hintsToggle.SetIsOnWithoutNotify(HintSettings.Enabled);

            var label = UIRectFactory.CreateCentered("Label", root, new Vector2(0, -34), new Vector2(112, 27))
                .gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            var sourceLabel = source.GetComponentInChildren<TMPro.TMP_Text>(true);

            if (sourceLabel != null)
            {
                label.font = sourceLabel.font;
            }
            else
            {
                label.font = Resources.Load<TMPro.TMP_FontAsset>("Fonts/Eno Black SDF");
            }

            label.fontSize = labelFontSize;
            label.color = new Color32(92, 62, 47, 255);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            LocalizationBinder.Set(label, "Hints");

            foreach (string name in new[] { "RestartButton", "RestartButtonShadow" })
            {
                if (panel.Find(name) is RectTransform rect)
                    rect.anchoredPosition = new Vector2(62, rect.anchoredPosition.y);
            }
        }

        private void OnHintsChanged(bool enabled)
        {
            HintSettings.SetEnabled(enabled);
            OnButtonClicked();
        }

        private void RefreshHintsLamp()
        {
            if (_hintsLamp != null)
                _hintsLamp.color = HintSettings.Enabled ? Color.white : HintLampGraphic.DisabledTint;
        }

        private void OnMusicVolumeChanged(float value)
        {
            if (GameAudio != null)
                GameAudio.MusicVolume = value;

            UpdateVolumeLabel(_musicVolumeLabel, value);
        }

        private void OnSfxVolumeChanged(float value)
        {
            if (GameAudio != null)
                GameAudio.SfxVolume = value;

            UpdateVolumeLabel(_sfxVolumeLabel, value);
        }

        private void OnMusicChanged(bool value)
        {
            if (GameAudio != null)
            {
                GameAudio.MusicOn = value;
            }
        }

        private void OnSfxChanged(bool value)
        {
            if (GameAudio != null)
            {
                GameAudio.SfxOn = value;
            }
        }
    }
}
