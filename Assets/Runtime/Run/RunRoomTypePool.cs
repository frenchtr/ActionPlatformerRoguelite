using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Designer-authored weight and scene pool for one mid-run room type.
    /// </summary>
    [Serializable]
    public struct RunRoomTypePool
    {
        [SerializeField]
        private RoomType roomType;

        [SerializeField]
        private float weight;

        [SerializeField]
        private string[] sceneNames;

        public RoomType RoomType => this.roomType;

        public float Weight => this.weight;

        public string[] SceneNames => this.sceneNames;

        public RunRoomTypePool(RoomType roomType, float weight, params string[] sceneNames)
        {
            this.roomType = roomType;
            this.weight = weight;
            this.sceneNames = sceneNames ?? Array.Empty<string>();
        }
    }
}
