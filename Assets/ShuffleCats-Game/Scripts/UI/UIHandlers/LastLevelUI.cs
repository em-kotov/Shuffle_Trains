using UnityEngine;
using UnityEngine.UI;
using ShuffleCats.GameManagers;

namespace ShuffleCats.UI.UIHandlers
{
    public class LastLevelUI : UIPanel
    {
        [SerializeField] private Button _playAgainButton;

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
    }
}
