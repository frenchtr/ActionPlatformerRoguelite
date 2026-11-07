using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public static class SceneFlow
    {
        public const string HubSceneName = "Hub";
        public const string RunSceneName = "Prototype";

        public static void LoadHub()
        {
            SceneManager.LoadScene(HubSceneName);
        }

        public static void LoadRun()
        {
            SceneManager.LoadScene(RunSceneName);
        }
    }
}
