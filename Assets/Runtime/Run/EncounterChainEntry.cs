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

        [SerializeField]
        private GameObject roomPrefab;

        public RoomType RoomType => this.roomType;

        public string SceneName => this.sceneName;

        public GameObject RoomPrefab => this.roomPrefab;

        public EncounterChainEntry(RoomType roomType, string sceneName, GameObject roomPrefab = null)
        {
            this.roomType = roomType;
            this.sceneName = sceneName;
            this.roomPrefab = roomPrefab;
        }
    }
}
