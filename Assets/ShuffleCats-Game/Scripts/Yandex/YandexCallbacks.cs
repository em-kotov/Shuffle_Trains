using System;
using UnityEngine;

namespace ShuffleCats.Yandex
{
    [Serializable]
    internal sealed class YandexCallbacks
    {
        [SerializeField] private string Focus = nameof(YandexBridge.OnBrowserFocusChanged);
        [SerializeField] private string Pause = nameof(YandexBridge.OnGameApiPause);
        [SerializeField] private string Resume = nameof(YandexBridge.OnGameApiResume);
        [SerializeField] private string Initialized = nameof(YandexBridge.OnSdkInitialized);
        [SerializeField] private string InitFailed = nameof(YandexBridge.OnSdkFailed);
        [SerializeField] private string AdOpened = nameof(YandexBridge.OnAdvOpened);
        [SerializeField] private string AdClosed = nameof(YandexBridge.OnAdvClosed);
        [SerializeField] private string DataSaved = nameof(YandexBridge.OnDataSaved);
        [SerializeField] private string DataLoaded = nameof(YandexBridge.OnDataLoaded);
        [SerializeField] private string Leaderboard = nameof(YandexBridge.OnLeaderboardResult);
        [SerializeField] private string AuthDialog = nameof(YandexBridge.OnAuthDialogState);
    }
}
