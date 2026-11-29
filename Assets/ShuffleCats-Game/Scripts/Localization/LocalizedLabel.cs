using TMPro;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace ShuffleCats.Languages
{
    public sealed class LocalizedLabel : LocalizeStringEvent
    {
        private TMP_Text _tmp;
        private Text _text;

        protected override void OnEnable()
        {
            if (!TryGetComponent(out _tmp))
                TryGetComponent(out _text);

            base.OnEnable();
        }

        protected override void UpdateString(string value)
        {
            if (_tmp != null)
            {
                _tmp.text = value;
                LayoutRebuilder.MarkLayoutForRebuild(_tmp.rectTransform);
            }
            else if (_text != null)
            {
                _text.text = value;
            }

            base.UpdateString(value);
        }
    }
}
