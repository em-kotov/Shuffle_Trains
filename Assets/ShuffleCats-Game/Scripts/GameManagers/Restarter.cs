using UnityEngine.SceneManagement;

namespace ShuffleCats.GameManagers
{
    public static class Restarter
    {
        public static void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
