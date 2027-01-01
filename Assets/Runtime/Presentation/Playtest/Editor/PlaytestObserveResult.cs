using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    /// <summary>
    /// Status plus the Game View and Scene View files written by one observe call.
    /// </summary>
    [Serializable]
    public sealed class PlaytestObserveResult
    {
        public PlaytestStatus Status;
        public bool SceneFramed;
        public string GameViewPath;
        public string SceneViewPath;
        public string[] Warnings = Array.Empty<string>();
    }
}
