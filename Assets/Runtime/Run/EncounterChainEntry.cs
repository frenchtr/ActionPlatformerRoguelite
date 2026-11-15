using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [Serializable]
    public struct EncounterChainEntry
    {
        [SerializeField]
        private string sceneName;

        [SerializeField]
        private RoomType roomType;

        public string SceneName => this.sceneName;

        public RoomType RoomType => this.roomType;

        public EncounterChainEntry(string sceneName, RoomType roomType)
        {
            this.sceneName = sceneName;
            this.roomType = roomType;
        }
    }
}
