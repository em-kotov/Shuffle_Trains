using System;
using UnityEngine;

namespace ShuffleCats.Yandex
{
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
}
