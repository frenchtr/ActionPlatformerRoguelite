namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public enum PauseToggleResult
    {
        Shown = 0,
        Hidden = 1,
        Ignored = 2,
    }

    /// <summary>
    /// Decides whether Escape / Start opens pause, closes it, or does nothing.
    /// Pause is an exclusive screen and draws under overlays, so it stays closed
    /// while another screen or any overlay already owns the display.
    /// </summary>
    public static class PauseMenuPolicy
    {
        public static PauseToggleResult Toggle(bool pauseIsActive, bool otherExclusiveScreen, bool anyOverlay)
        {
            if (pauseIsActive)
            {
                return PauseToggleResult.Hidden;
            }

            if (otherExclusiveScreen || anyOverlay)
            {
                return PauseToggleResult.Ignored;
            }

            return PauseToggleResult.Shown;
        }

        /// <summary>
        /// UI/Cancel resumes pause. The press that opened the menu is the Pause binding
        /// (Escape is also Cancel), so that same frame must not close it again.
        /// Cancel on the settings page steps back instead of resuming.
        /// </summary>
        public static bool ResumeOnCancel(
            bool pauseIsActive,
            bool returningHome,
            bool openedThisFrame,
            bool settingsOpen = false)
        {
            return pauseIsActive && !returningHome && !openedThisFrame && !settingsOpen;
        }

        /// <summary>
        /// UI/Cancel on the settings page returns to the pause actions.
        /// The press that opened pause must not also close the page.
        /// </summary>
        public static bool CloseSettingsOnCancel(bool pauseIsActive, bool settingsOpen, bool openedThisFrame)
        {
            return pauseIsActive && settingsOpen && !openedThisFrame;
        }
    }
}
