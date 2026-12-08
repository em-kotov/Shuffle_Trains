using ShuffleCats.GameManagers;
using UnityEngine;
using UnityEngine.UI;

namespace ShuffleCats.UI.UIHandlers
{
    public class LastLevelUI : UIPanel
    {
        [SerializeField] private Button _playAgainButton;

        public void ShowWindow()
        {
            this.Show();
            _playAgainButton.interactable = true;

            if (GameAudio != null)
                GameAudio.PlayWin();
        }

        public void HideWindow()
        {
            _playAgainButton.interactable = false;
            this.Hide();
        }

        private static void OnPlayAgainClicked() => LevelLoader.RestartFromFirstLevel();

        private void OnEnable()
        {
            _playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            _playAgainButton.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
            _playAgainButton.onClick.RemoveListener(OnButtonClicked);
        }
    }
}
