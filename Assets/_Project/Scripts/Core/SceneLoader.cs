using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ghaith.Core
{
    /// <summary>Saves progress, then loads the next scene asynchronously.</summary>
    public static class SceneLoader
    {
        public static void Load(string sceneName)
        {
            GameProgress.Save();
            Time.timeScale = 1f;
            GameInput.UIBlocking = false;
            SceneManager.LoadSceneAsync(sceneName);
        }
    }
}
