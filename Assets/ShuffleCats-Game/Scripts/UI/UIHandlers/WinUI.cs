using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ShuffleCats.GameManagers;
using ShuffleCats.Languages;

namespace ShuffleCats.UI.UIHandlers
{
    public class WinUI : UIPanel
    {
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Button _nextButton;

        private int _playedIndex;

        private void OnNextClicked() => LevelLoader.LoadNextLevel(_playedIndex);

        private void OnEnable()
        {
            _nextButton.onClick.AddListener(OnNextClicked);
            _nextButton.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _nextButton.onClick.RemoveListener(OnNextClicked);
            _nextButton.onClick.RemoveListener(OnButtonClicked);
        }

        public void ShowWindow(int levelNumber)
        {
            this.Show();
            _nextButton.interactable = true;
            ShowText(levelNumber);

            if (GameAudio != null)
                GameAudio.PlayWin();
        }

        public void Initialize(int playedIndex)
        {
            _playedIndex = playedIndex;
            _nextButton.interactable = false;
            this.Hide();
        }

        private void ShowText(int levelNumber)
        {
            LocalizationBinder.Set(_levelText, "Level {0} completed!", levelNumber);
        }
    }
}
