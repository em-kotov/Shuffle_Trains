using System;

namespace ShuffleCats.Yandex
{
    internal class PendingLeaderboardRequest
    {
        public float Deadline { get; set; }

        public Action<LeaderboardResult> Callback { get; set; }
    }
}
