using System;
using UnityEngine;

namespace ShuffleCats.Yandex
{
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
}
