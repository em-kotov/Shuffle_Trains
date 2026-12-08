using System;
using System.Globalization;
using UnityEngine;

namespace ShuffleCats.GameManagers
{
    public static class HintSettings
    {
        public static event Action Changed;

        public static bool Enabled { get; private set; }

        public static long ChangedAt { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Load()
        {
            Enabled = PlayerPrefs.GetInt(SaveKeys.Hints, 1) != 0;
            long.TryParse(
                PlayerPrefs.GetString(SaveKeys.HintsChangedAt, string.Empty),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out long timestamp);
            ChangedAt = timestamp > 0 ? timestamp : (PlayerPrefs.HasKey(SaveKeys.Hints) ? 1 : 0);
        }

        public static void SetEnabled(bool enabled)
        {
            if (Enabled == enabled)
                return;

            Store(enabled, Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), ChangedAt + 1));
            LocalSave.RequestUpload();
        }

        internal static void Merge(bool enabled, long timestamp)
        {
            if (timestamp > ChangedAt)
                Store(enabled, timestamp);
            else if (ChangedAt > timestamp)
                LocalSave.RequestUpload();
        }

        private static void Store(bool enabled, long timestamp)
        {
            Enabled = enabled;
            ChangedAt = timestamp;
            PlayerPrefs.SetInt(SaveKeys.Hints, enabled ? 1 : 0);
            PlayerPrefs.SetString(SaveKeys.HintsChangedAt, timestamp.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
