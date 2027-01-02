using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    /// <summary>
    /// Shared inspect flag so Pause, Select, and Active Boons agree on who owns the pause.
    /// </summary>
    public static class ActiveBoonsInspectSession
    {
        private static Action closeRequested;

        public static bool IsOpen { get; private set; }

        public static void Open(Action close)
        {
            closeRequested = close;
            IsOpen = true;
        }

        public static void Close()
        {
            IsOpen = false;
            closeRequested = null;
        }

        public static bool TryClose()
        {
            if (!IsOpen)
            {
                return false;
            }

            var close = closeRequested;
            Close();
            close?.Invoke();
            return true;
        }
    }
}
