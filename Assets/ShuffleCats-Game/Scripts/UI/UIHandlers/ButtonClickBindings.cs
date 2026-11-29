using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShuffleCats.UI.UIHandlers
{
    internal sealed class ButtonClickBindings
    {
        private readonly List<(Button Button, UnityAction Handler)> Bindings = new ();
        private bool _enabled;

        public void Add(Button button, UnityAction handler)
        {
            Bindings.Add((button, handler));
            if (_enabled)
                button.onClick.AddListener(handler);
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            foreach (var (button, handler) in Bindings)
            {
                if (button != null)
                    button.onClick.AddListener(handler);
            }
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            foreach (var (button, handler) in Bindings)
            {
                if (button != null)
                    button.onClick.RemoveListener(handler);
            }
        }
    }
}
