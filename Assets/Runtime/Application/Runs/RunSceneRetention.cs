namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Decides which loaded scenes a run reset must remove.
    /// Generated encounter modules and the previous Hub go. The shell and DontDestroyOnLoad stay.
    /// </summary>
    public static class RunSceneRetention
    {
        public static bool ShouldUnloadOnRunReset(string sceneName, string shellSceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            if (sceneName == "DontDestroyOnLoad")
            {
                return false;
            }

            if (sceneName == RunSceneLoader.GameplaySceneName
                || sceneName == RunSceneLoader.RunSceneName
                || sceneName == shellSceneName)
            {
                return false;
            }

            return true;
        }
    }
}
