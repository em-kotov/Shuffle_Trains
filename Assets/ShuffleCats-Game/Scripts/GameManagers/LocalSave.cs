using System;
using UnityEngine;

namespace ShuffleCats.GameManagers
{
    public static class LocalSave
    {
        public static event Action UploadRequested;
        public static event Action Restored;

        internal static void NotifyRestored() => Restored?.Invoke();

        public static void Save()
        {
            PlayerPrefs.Save();
            RequestUpload();
        }

        public static void RequestUpload() => UploadRequested?.Invoke();
    }
}
