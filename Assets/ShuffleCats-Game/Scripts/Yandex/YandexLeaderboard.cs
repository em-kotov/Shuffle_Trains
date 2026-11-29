using System;
using System.Collections.Generic;
using UnityEngine;
using ShuffleCats.GameManagers;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ShuffleCats.Yandex
{
    public static class YandexLeaderboard
    {
        public const string TechnicalName = "levelsCompleted";
        private const float RequestTimeout = 45f;
        private static readonly Dictionary<int, PendingLeaderboardRequest> Pending = new ();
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

        private static void SubmitScore()
        {
            const float submitRetryDelaySeconds = 30f;

            _submitting = true;
            int score = LevelProgress.BestCompletedLevel;
            Send("submit", result =>
            {
                _submitting = false;
                _nextSubmitAt = Time.realtimeSinceStartup + submitRetryDelaySeconds;

                _scoreDirty = result.Status != "unauthorized" &&
                    (result.Succeeded == false || LevelProgress.BestCompletedLevel > score);
            });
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

            var request = new LeaderboardRequest { Id = ++_nextId, Action = action,
                Score = LevelProgress.BestCompletedLevel };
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

    // Keep serialized field names in leaderboard messages unchanged: JsonUtility uses them as JSON keys.
    [Serializable]
    public class LeaderboardEntry
    {
        [SerializeField]
        private int rank;

        [SerializeField]
        private int score;

        [SerializeField]
        private string name;

        [SerializeField]
        private bool isUser;

        public int Rank { get => rank; set => rank = value; }

        public int Score { get => score; set => score = value; }

        public string Name { get => name; set => name = value; }

        public bool IsUser { get => isUser; set => isUser = value; }
    }

    [Serializable]
    public class LeaderboardResult
    {
        [SerializeField]
        private int id;

        [SerializeField]
        private string status;

        [SerializeField]
        private bool authorized;

        [SerializeField]
        private bool authorizationKnown;

        [SerializeField]
        private int userRank;

        [SerializeField]
        private int bestScore;

        [SerializeField]
        private int retryAfter;

        [SerializeField]
        private string scoreStatus;

        [SerializeField]
        private LeaderboardEntry[] entries = Array.Empty<LeaderboardEntry>();

        public int Id { get => id; set => id = value; }

        public string Status { get => status; set => status = value; }

        public bool Authorized { get => authorized; set => authorized = value; }

        public bool AuthorizationKnown { get => authorizationKnown; set => authorizationKnown = value; }

        public int UserRank { get => userRank; set => userRank = value; }

        public int BestScore { get => bestScore; set => bestScore = value; }

        public int RetryAfter { get => retryAfter; set => retryAfter = value; }

        public string ScoreStatus { get => scoreStatus; set => scoreStatus = value; }

        public LeaderboardEntry[] Entries { get => entries; set => entries = value; }

        public bool Succeeded => Status == "ok";
    }

    [Serializable]
    internal class LeaderboardRequest
    {
        [SerializeField]
        private int id;

        [SerializeField]
        private string action;

        [SerializeField]
        private string name = YandexLeaderboard.TechnicalName;

        [SerializeField]
        private int score;

        public int Id { get => id; set => id = value; }

        public string Action { get => action; set => action = value; }

        public string Name { get => name; set => name = value; }

        public int Score { get => score; set => score = value; }
    }

    internal class PendingLeaderboardRequest
    {
        public float Deadline { get; set; }

        public Action<LeaderboardResult> Callback { get; set; }
    }
}
