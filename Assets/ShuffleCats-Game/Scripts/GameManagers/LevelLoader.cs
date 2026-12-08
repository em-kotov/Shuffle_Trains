using ShuffleCats.Yandex;
using UnityEngine.SceneManagement;

namespace ShuffleCats.GameManagers
{
    public static class LevelLoader
    {
        public static void LoadNextLevel(int playedIndex)
        {
            LevelProgress.Advance(playedIndex);
            YandexSdk.ShowInterstitial(ReloadActiveScene);
        }

        public static void RestartFromFirstLevel()
        {
            LevelProgress.Reset();
            YandexSdk.ShowInterstitial(ReloadActiveScene);
        }

        private static void ReloadActiveScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
