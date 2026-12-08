using System;
using ShuffleCats.GameManagers;
using UnityEngine;

namespace ShuffleCats.Yandex
{
    public sealed class CloudSave
    {
        private const float SecondsBetweenPushes = 3f;
        private const float RetryDelaySeconds = 30f;
        private const float RequestTimeoutSeconds = 15f;

        private SyncState _state;
        private bool _dirty;
        private float _deadline;
        private float _lastPushTime = float.NegativeInfinity;
        private int _requestId;
        private Action _loadCallback;

        private enum SyncState
        {
            NotStarted,
            Loading,
            WaitingToRetryLoad,
            Ready,
            Writing,
        }

        public void Load(Action onLoaded)
        {
            if (_state == SyncState.Ready || _state == SyncState.Writing)
            {
                onLoaded?.Invoke();
                return;
            }

            _loadCallback += onLoaded;
            if (_state == SyncState.NotStarted)
                StartLoad();
        }

        public void OnUploadRequested() => _dirty = true;

        public void Tick()
        {
            float now = Time.unscaledTime;
            switch (_state)
            {
                case SyncState.Loading:
                    if (now >= _deadline)
                        OnDataLoaded(_requestId, string.Empty);
                    break;

                case SyncState.WaitingToRetryLoad:
                    if (now >= _deadline && YandexSdk.IsInitialized)
                        StartLoad();
                    break;

                case SyncState.Ready:
                    if (_dirty && YandexSdk.IsInitialized && now - _lastPushTime >= SecondsBetweenPushes)
                        StartWrite(now);
                    break;

                case SyncState.Writing:
                    if (now >= _deadline)
                        OnWriteCompleted(_requestId, false);
                    break;
            }
        }

        internal void OnWriteCompleted(int requestId, bool saved)
        {
            if (requestId < _requestId && saved)
            {
                // An older write may have reached the cloud after a newer one.
                _dirty = true;
                return;
            }

            if (_state != SyncState.Writing || requestId != _requestId)
                return;

            _state = SyncState.Ready;
            if (!saved)
                _dirty = true;
        }

        internal void OnDataLoaded(int requestId, string json)
        {
            if (_state != SyncState.Loading || requestId != _requestId)
                return;

            bool loaded = !string.IsNullOrEmpty(json) && ApplyIfNewer(json);
            _state = loaded ? SyncState.Ready : SyncState.WaitingToRetryLoad;
            _deadline = Time.unscaledTime + RetryDelaySeconds;
            Action callback = _loadCallback;
            _loadCallback = null;
            callback?.Invoke();
        }

        private void StartLoad()
        {
            _state = SyncState.Loading;
            _deadline = Time.unscaledTime + RequestTimeoutSeconds;
            YandexSdk.LoadData(++_requestId);
        }

        private void StartWrite(float now)
        {
            _dirty = false;
            _lastPushTime = now;
            _deadline = now + RequestTimeoutSeconds;
            _state = SyncState.Writing;
            YandexSdk.SaveData(++_requestId, JsonUtility.ToJson(SaveSnapshot.ReadFromLocal()));
        }

        private bool ApplyIfNewer(string json)
        {
            var cloud = new SaveSnapshot { Version = 0 };

            try
            {
                JsonUtility.FromJsonOverwrite(json, cloud);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"CloudSave - unreadable cloud snapshot, keeping local progress ({exception.Message})");
                return false;
            }

            cloud.MergeHints();
            if (cloud.Version <= 0)
            {
                return true;
            }

            LevelProgress.MergeBestCompletedLevel(Mathf.Max(cloud.BestCompletedLevel, cloud.LevelIndex));

            if (cloud.IsAheadOf(SaveSnapshot.ReadFromLocal()) == false)
            {
                return true;
            }

            cloud.ApplyToLocal();
            LocalSave.NotifyRestored();
            return true;
        }
    }
}
