namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    public static class TimeScopeIds
    {
        public const string UiPause = "ui-pause";
        public const string Hitstop = "hitstop";
        public const string Debug = "debug";
    }

    public static class TimeScopePriorities
    {
        public const int Pause = 100;
        public const int Hitstop = 50;
        public const int Debug = 10;
    }
}
