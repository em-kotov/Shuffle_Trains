using ShuffleCats.GameManagers;
using ShuffleCats.Yandex;
using UnityEngine;
using UnityEngine.UI;

namespace ShuffleCats.UI.UIHandlers
{
    public class LossUI : UIPanel
    {
        [SerializeField] private Button _restartButton;

        public Button RestartButton => _restartButton;

        public void ShowWindow()
        {
            this.Show();
            _restartButton.interactable = true;
            YandexSdk.GameplayStop();
        }

        public void HideWindow()
        {
            _restartButton.interactable = false;
            this.Hide();
        }

        private static void OnRestartClicked() => Restarter.ReloadScene();

        private void OnEnable()
        {
            _restartButton.onClick.AddListener(OnRestartClicked);
            _restartButton.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _restartButton.onClick.RemoveListener(OnRestartClicked);
            _restartButton.onClick.RemoveListener(OnButtonClicked);
        }
    }
}
