using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
{
    [Serializable]
    public struct EncounterChainEntry
    {
        [SerializeField]
        private SceneReference scene;

        [SerializeField]
        [HideInInspector]
        private string sceneName;

        [SerializeField]
        private RoomType roomType;

        public string SceneName => this.scene.IsAssigned ? this.scene.SceneName : (this.sceneName ?? string.Empty);

        public RoomType RoomType => this.roomType;

        public EncounterChainEntry(string sceneName, RoomType roomType)
        {
            this.scene = new SceneReference(sceneName);
            this.sceneName = string.Empty;
            this.roomType = roomType;
        }

        internal EncounterChainEntry Migrated()
        {
            if (!this.scene.IsAssigned && !string.IsNullOrEmpty(this.sceneName))
            {
                this.scene = new SceneReference(this.sceneName);
            }

            if (this.scene.IsAssigned)
            {
                this.sceneName = string.Empty;
            }

            return this;
        }
    }
}
