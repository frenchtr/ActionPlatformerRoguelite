using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core
{
    /// <summary>
    /// Loadable scene name plus the asset GUID the inspector uses to show that scene.
    /// </summary>
    [Serializable]
    public struct SceneReference
    {
        [SerializeField]
        private string sceneName;

        [SerializeField]
        private string assetGuid;

        public string SceneName => this.sceneName ?? string.Empty;

        public string AssetGuid => this.assetGuid ?? string.Empty;

        public bool IsAssigned => this.SceneName.Length > 0;

        public SceneReference(string sceneName, string assetGuid = "")
        {
            this.sceneName = sceneName ?? string.Empty;
            this.assetGuid = assetGuid ?? string.Empty;
        }
    }
}
