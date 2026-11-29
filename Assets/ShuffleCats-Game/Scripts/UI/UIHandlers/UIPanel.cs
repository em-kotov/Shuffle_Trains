using UnityEngine;
using ShuffleCats.Audio;

namespace ShuffleCats.UI.UIHandlers
{
    public abstract class UIPanel : MonoBehaviour, IAudioConsumer
    {
        [SerializeField] private CanvasGroup _panel;

        public IGameAudio GameAudio { protected get; set; }

        protected void OnButtonClicked() => GameAudio?.PlayUIClick();

        public bool IsVisible => _panel != null && _panel.gameObject.activeInHierarchy && _panel.alpha > 0f;

        public virtual bool BlocksGameplay => IsVisible;

        protected void BindPanel(CanvasGroup panel) => _panel = panel;

        protected virtual void Show()
        {
            const float backdropOpacity = 0.6f;

            if (_panel.TryGetComponent<UnityEngine.UI.Image>(out var backdrop))
            {
                backdrop.enabled = true;
                backdrop.color = new Color(0f, 0f, 0f, backdropOpacity);
                backdrop.sprite = null;
                backdrop.type = UnityEngine.UI.Image.Type.Simple;
                backdrop.raycastTarget = true;
            }

            _panel.alpha = 1;
            _panel.blocksRaycasts = true;
            _panel.interactable = true;
            _panel.gameObject.SetActive(true);
        }

        protected virtual void Hide()
        {
            _panel.alpha = 0;
            _panel.blocksRaycasts = false;
            _panel.interactable = false;
            _panel.gameObject.SetActive(false);
        }
    }
}
