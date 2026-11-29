using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ShuffleCats.Audio;
using ShuffleCats.Car.Parking;
using ShuffleCats.Languages;
using ShuffleCats.LevelManagers.Layout;
using ShuffleCats.Yandex;
using ShuffleCats.Wallets;

namespace ShuffleCats.GameManagers
{
    public class Bootstrap : MonoBehaviour
    {
        private const float SdkTimeout = 8f;
        private const float CloudSaveTimeout = 5f;

        [SerializeField] private int _firstLevelIndex = 1;

        [SerializeField] private AudioManager _audio;

        [SerializeField] private Wallet _wallet;

        private readonly CloudSave CloudSaves = new CloudSave();

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (_audio != null)
                LocalSave.Restored += _audio.OnCloudSaveApplied;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_audio != null)
                LocalSave.Restored -= _audio.OnCloudSaveApplied;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (LevelManager level in root.GetComponentsInChildren<LevelManager>(true))
                    level.BindWallet(_wallet);

                foreach (IAudioConsumer consumer in root.GetComponentsInChildren<IAudioConsumer>(true))
                    consumer.GameAudio = _audio;

                foreach (ParkingCar car in root.GetComponentsInChildren<ParkingCar>(true))
                    car.MeowAudio = _audio;
            }
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _wallet.GameAudio = _audio;

            LocalSave.UploadRequested += CloudSaves.OnUploadRequested;
            YandexBridge.DataLoaded += CloudSaves.OnDataLoaded;
            YandexBridge.DataSaved += CloudSaves.OnWriteCompleted;
            YandexSdk.Initialize();
            StartCoroutine(LoadFirstLevel());
        }

        private void Update() => CloudSaves.Tick();

        private void OnDestroy()
        {
            LocalSave.UploadRequested -= CloudSaves.OnUploadRequested;
            YandexBridge.DataLoaded -= CloudSaves.OnDataLoaded;
            YandexBridge.DataSaved -= CloudSaves.OnWriteCompleted;
        }

        private IEnumerator LoadFirstLevel()
        {
            yield return WaitUntilOrTimeout(() => YandexSdk.IsResolved, SdkTimeout);

            yield return Localization.Initialize();
            LocalizationBinder.Create();

            bool cloudSaveReady = false;
            CloudSaves.Load(() => cloudSaveReady = true);

            yield return WaitUntilOrTimeout(() => cloudSaveReady, CloudSaveTimeout);

            YandexLeaderboard.SyncScore();

            yield return SceneManager.LoadSceneAsync(_firstLevelIndex, LoadSceneMode.Single);

            YandexSdk.GameReady();
            YandexSdk.GameplayStart();
        }

        private IEnumerator WaitUntilOrTimeout(Func<bool> condition, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;

            while (condition() == false && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }
    }
}
