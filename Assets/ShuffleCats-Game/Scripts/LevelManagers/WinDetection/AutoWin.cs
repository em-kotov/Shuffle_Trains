using System;
using ShuffleCats.UI.UIHandlers;
using ShuffleCats.Yandex;
using UnityEngine;

namespace ShuffleCats.LevelManagers.WinDetection
{
    public class AutoWin : MonoBehaviour
    {
        [SerializeField] private WinUI _winUI;
        [SerializeField] private LastLevelUI _lastLevelUI;

        private int _totalCarsCount;
        private int _currentCarsCount;
        private int _levelNumber;
        private bool _isLastLevel;

        public event Action LevelCompleted;

        public void Initialize(int totalCarsCount, int levelNumber, bool isLastLevel, int playedIndex)
        {
            _totalCarsCount = totalCarsCount;
            _levelNumber = levelNumber;
            _isLastLevel = isLastLevel;
            _currentCarsCount = 0;

            _winUI.Initialize(playedIndex);

            if (_lastLevelUI != null)
                _lastLevelUI.HideWindow();
        }

        public void AddCar()
        {
            _currentCarsCount++;

            if (_currentCarsCount == _totalCarsCount)
            {
                CompleteLevel();
            }
        }

        public void CompleteLevel()
        {
            LevelCompleted?.Invoke();
            YandexSdk.GameplayStop();

            if (_isLastLevel && _lastLevelUI != null)
            {
                _lastLevelUI.ShowWindow();
            }
            else
            {
                _winUI.ShowWindow(_levelNumber);
            }
        }
    }
}
