using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [Serializable]
    public struct EncounterChainEntry
    {
        [SerializeField]
        private RoomType roomType;

        [SerializeField]
        private string sceneName;

        public RoomType RoomType => this.roomType;

        public string SceneName => this.sceneName;

        public EncounterChainEntry(RoomType roomType, string sceneName)
        {
            this.roomType = roomType;
            this.sceneName = sceneName;
        }
    }
}
