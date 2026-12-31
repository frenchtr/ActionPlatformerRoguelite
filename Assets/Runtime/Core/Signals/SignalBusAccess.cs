using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Core.Signals
{
    /// <summary>
    /// Shared fallback to the active signal bus. The application host publishes
    /// the active bus here so lower layers do not reach into the application
    /// composition root.
    /// </summary>
    public static class SignalBusAccess
    {
        public static ISignalBus Current { get; set; }
    }
}
