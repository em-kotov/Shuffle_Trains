using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShuffleCats.Yandex
{
    public class YandexBridge : MonoBehaviour
    {
        public const string ObjectName = "YandexGamesBridge";

        private static YandexBridge _instance;

        public static event Action<int, string> DataLoaded;

        public static event Action<int, bool> DataSaved;

        public static YandexBridge Create()
        {
            if (_instance != null)
            {
                return _instance;
            }

            GameObject host = new GameObject(ObjectName);
            _instance = host.AddComponent<YandexBridge>();
            DontDestroyOnLoad(host);

            return _instance;
        }

        public static void ReportDataLoaded(int requestId, string json)
        {
            DataLoaded?.Invoke(requestId, json);
        }

        [UnityEngine.Scripting.Preserve]
        public void OnGameApiPause(string unusedMessage)
        {
            YandexSdk.HandleSdkPause(true);
        }

        [UnityEngine.Scripting.Preserve]
        public void OnGameApiResume(string unusedMessage)
        {
            YandexSdk.HandleSdkPause(false);
        }

        [UnityEngine.Scripting.Preserve]
        public void OnSdkInitialized(string unusedMessage)
        {
            YandexSdk.HandleSdkInitialized();
        }

        [UnityEngine.Scripting.Preserve]
        public void OnSdkFailed(string reason)
        {
            YandexSdk.HandleSdkFailed(reason);
        }

        [UnityEngine.Scripting.Preserve]
        public void OnAdvOpened(string unusedMessage)
        {
            // The JS bridge requires this callback; the pause is already applied when requesting the ad.
        }

        [UnityEngine.Scripting.Preserve]
        public void OnAdvClosed(string unusedMessage)
        {
            YandexSdk.HandleInterstitialClosed();
        }

        [UnityEngine.Scripting.Preserve]
        public void OnDataSaved(string reply)
        {
            if (TryReadReply(reply, out int id, out string saved))
                DataSaved?.Invoke(id, saved == "1");
        }

        [UnityEngine.Scripting.Preserve]
        public void OnDataLoaded(string reply)
        {
            if (TryReadReply(reply, out int id, out string json))
                ReportDataLoaded(id, json);
        }

        [UnityEngine.Scripting.Preserve]
        public void OnLeaderboardResult(string json) => YandexLeaderboard.Receive(json);

        [UnityEngine.Scripting.Preserve]
        public void OnAuthDialogState(string open) => YandexSdk.HandleAuthDialog(open == "1");

        [UnityEngine.Scripting.Preserve]
        public void OnBrowserFocusChanged(string focused)
        {
            YandexSdk.HandleBrowserFocus(focused == "1");
        }

        private static bool TryReadReply(string reply, out int id, out string payload)
        {
            id = 0;
            payload = null;
            int separator = reply?.IndexOf('\n') ?? -1;
            if (separator < 1 || !int.TryParse(reply.Substring(0, separator), out id))
                return false;

            payload = reply.Substring(separator + 1);
            return true;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            YandexLeaderboard.Tick();
        }

        private void OnApplicationFocus(bool focused)
        {
            YandexSdk.HandleApplicationFocus(focused);
        }

        private void OnApplicationPause(bool paused)
        {
            YandexSdk.HandleApplicationPause(paused);
        }

        private void OnDestroy()
        {
            if (_instance != this)
            {
                return;
            }

            YandexSdk.Shutdown();
            _instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            YandexSdk.GameplayStart();
        }
    }
}
