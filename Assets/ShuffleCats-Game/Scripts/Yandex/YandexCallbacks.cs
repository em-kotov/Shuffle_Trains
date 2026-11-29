using System;

namespace ShuffleCats.Yandex
{
    [Serializable]
    internal sealed class YandexCallbacks
    {
        public string Focus = nameof(YandexBridge.OnBrowserFocusChanged);
        public string Pause = nameof(YandexBridge.OnGameApiPause);
        public string Resume = nameof(YandexBridge.OnGameApiResume);
        public string Initialized = nameof(YandexBridge.OnSdkInitialized);
        public string InitFailed = nameof(YandexBridge.OnSdkFailed);
        public string AdOpened = nameof(YandexBridge.OnAdvOpened);
        public string AdClosed = nameof(YandexBridge.OnAdvClosed);
        public string DataSaved = nameof(YandexBridge.OnDataSaved);
        public string DataLoaded = nameof(YandexBridge.OnDataLoaded);
        public string Leaderboard = nameof(YandexBridge.OnLeaderboardResult);
        public string AuthDialog = nameof(YandexBridge.OnAuthDialogState);
    }
}
