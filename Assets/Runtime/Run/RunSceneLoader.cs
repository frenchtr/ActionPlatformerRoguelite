using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public static class RunSceneLoader
    {
        public const string HubSceneName = "Hub";
        public const string RunSceneName = "RunShell";

        public static void LoadHub()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(HubSceneName);
        }

        public static void LoadRun()
        {
            SceneManager.LoadScene(RunSceneName);
        }
    }
}
