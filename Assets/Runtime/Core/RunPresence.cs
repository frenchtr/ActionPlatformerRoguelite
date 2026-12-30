namespace TravisRFrench.ActionPlatformerRoguelite.Core
{
    /// <summary>
    /// Tracks whether a run controller is present in the loaded scene. Gameplay
    /// objects use this instead of searching for the controller directly.
    /// </summary>
    public static class RunPresence
    {
        private static int activeControllers;

        public static bool IsPresent => activeControllers > 0;

        public static void Register()
        {
            activeControllers++;
        }

        public static void Unregister()
        {
            if (activeControllers > 0)
            {
                activeControllers--;
            }
        }
    }
}
