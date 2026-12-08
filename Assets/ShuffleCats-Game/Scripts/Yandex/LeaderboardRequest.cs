using System;
using UnityEngine;

namespace ShuffleCats.Yandex
{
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
}
