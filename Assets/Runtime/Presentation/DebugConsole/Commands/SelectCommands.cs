#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class SelectCommands
    {
        [Command("select", "Show sticky selection, or select <token> / select <kind> <id> / select clear.")]
        private static string Select(string arg0 = null, string arg1 = null)
        {
            if (string.IsNullOrWhiteSpace(arg0))
            {
                return DebugConsoleSelection.Describe();
            }

            if (string.IsNullOrWhiteSpace(arg1))
            {
                return DebugConsoleSelection.Set(arg0);
            }

            return DebugConsoleSelection.Set(arg0, arg1);
        }

        [Command("select.status", "Show the sticky debug selection.")]
        private static string Status() => DebugConsoleSelection.Describe();

        [Command("select.clear", "Clear the sticky debug selection.")]
        private static string Clear()
        {
            DebugConsoleSelection.Clear();
            return "select cleared.";
        }
    }
}
#endif
