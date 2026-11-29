using System;
using UnityEngine;
using UnityEngine.EventSystems;
using ShuffleCats.Yandex;

namespace ShuffleCats.Car.Input
{
    [RequireComponent(typeof(Collider))]
    public class ClickDetector : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
    {
        public event Action Pressed;

        public event Action Clicked;

        public bool InteractionAllowed { get; set; } = true;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (YandexSdk.IsPaused || InteractionAllowed == false)
                return;

            Pressed?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (YandexSdk.IsPaused || InteractionAllowed == false)
                return;

            Clicked?.Invoke();
        }
    }
}
