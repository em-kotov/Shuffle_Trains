using System;
using System.Collections.Generic;
using ShuffleCats.GameManagers;
using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ShuffleCats.Yandex
{
    public static class YandexLeaderboard
    {
        public const string TechnicalName = "levelsCompleted";
        private const float RequestTimeout = 45f;
        private static readonly Dictionary<int, PendingLeaderboardRequest> Pending = new();
        private static int _nextId;
        private static bool _scoreDirty;
        private static bool _submitting;
        private static float _nextSubmitAt;

        public static void Read(Action<LeaderboardResult> callback) => Send("read", callback);

        public static void Authorize(Action<LeaderboardResult> callback) => Send("authorize", callback);

        public static void SyncScore()
        {
            _scoreDirty = LevelProgress.BestCompletedLevel > 0;
        }

        public static void Tick()
        {
            if (Pending.Count > 0)
            {
                List<int> expired = null;

                foreach (var pair in Pending)
                {
                    if (Time.realtimeSinceStartup < pair.Value.Deadline)
                        continue;

                    expired ??= new List<int>();
                    expired.Add(pair.Key);
                }

                if (expired != null)
                {
                    foreach (int id in expired)
                        Complete(new LeaderboardResult { Id = id, Status = "timeout" });
                }
            }

            if (_scoreDirty == false || _submitting || YandexSdk.IsInitialized == false ||
                Time.realtimeSinceStartup < _nextSubmitAt)
                return;

            SubmitScore();
        }

        internal static void Receive(string json)
        {
            try
            {
                LeaderboardResult result = JsonUtility.FromJson<LeaderboardResult>(json);

                if (result != null)
                    Complete(result);
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"Yandex leaderboard returned invalid data: {exception.Message}");
            }
        }

        internal static void ResetSession()
        {
            Pending.Clear();
            _scoreDirty = _submitting = false;
            _nextSubmitAt = 0;
        }

        private static void SubmitScore()
        {
            const float submitRetryDelaySeconds = 30f;

            _submitting = true;
            int score = LevelProgress.BestCompletedLevel;
            Send(
                "submit",
                result =>
            {
                _submitting = false;
                _nextSubmitAt = Time.realtimeSinceStartup + submitRetryDelaySeconds;

                _scoreDirty = result.Status != "unauthorized" &&
                    (result.Succeeded == false || LevelProgress.BestCompletedLevel > score);
            });
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void YG_LeaderboardRequest(string json);
#endif

        private static void Send(string action, Action<LeaderboardResult> callback)
        {
            if (YandexSdk.IsInitialized == false)
            {
                callback?.Invoke(new LeaderboardResult { Status = "unavailable" });
                return;
            }

            var request = new LeaderboardRequest
            {
                Id = ++_nextId, Action = action,
                Score = LevelProgress.BestCompletedLevel,
            };
            PendingLeaderboardRequest pendingRequest = new PendingLeaderboardRequest();

            if (action == "authorize")
            {
                pendingRequest.Deadline = float.PositiveInfinity;
            }
            else
            {
                pendingRequest.Deadline = Time.realtimeSinceStartup + RequestTimeout;
            }

            pendingRequest.Callback = callback;
            Pending.Add(request.Id, pendingRequest);
#if UNITY_WEBGL && !UNITY_EDITOR
            YG_LeaderboardRequest(JsonUtility.ToJson(request));
#else
            Complete(new LeaderboardResult { Id = request.Id, Status = "unavailable" });
#endif
        }

        private static void Complete(LeaderboardResult result)
        {
            if (Pending.TryGetValue(result.Id, out PendingLeaderboardRequest request) == false)
                return;

            Pending.Remove(result.Id);
            result.Entries ??= Array.Empty<LeaderboardEntry>();

            if (result.Authorized && string.IsNullOrEmpty(result.ScoreStatus) == false)
                SyncScore();

            request.Callback?.Invoke(result);
        }
    }
}
