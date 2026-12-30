using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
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
        private SceneReference[] scenes;

        [SerializeField]
        [HideInInspector]
        private string[] sceneNames;

        public RoomType RoomType => this.roomType;

        public float Weight => this.weight;

        public string[] SceneNames => HasAssignedScene(this.scenes)
            ? NamesOf(this.scenes)
            : (this.sceneNames ?? Array.Empty<string>());

        public RunRoomTypePool(RoomType roomType, float weight, params string[] sceneNames)
        {
            this.roomType = roomType;
            this.weight = weight;
            this.scenes = Wrap(sceneNames);
            this.sceneNames = Array.Empty<string>();
        }

        internal RunRoomTypePool Migrated()
        {
            if (!HasAssignedScene(this.scenes) && this.sceneNames != null && this.sceneNames.Length > 0)
            {
                this.scenes = Wrap(this.sceneNames);
            }

            if (HasAssignedScene(this.scenes))
            {
                this.sceneNames = Array.Empty<string>();
            }

            return this;
        }

        private static SceneReference[] Wrap(string[] names)
        {
            if (names == null || names.Length == 0)
            {
                return Array.Empty<SceneReference>();
            }

            var wrapped = new SceneReference[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                wrapped[i] = new SceneReference(names[i]);
            }

            return wrapped;
        }

        private static string[] NamesOf(SceneReference[] sceneReferences)
        {
            var names = new string[sceneReferences.Length];
            for (var i = 0; i < sceneReferences.Length; i++)
            {
                names[i] = sceneReferences[i].SceneName;
            }

            return names;
        }

        private static bool HasAssignedScene(SceneReference[] sceneReferences)
        {
            if (sceneReferences == null || sceneReferences.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < sceneReferences.Length; i++)
            {
                if (sceneReferences[i].IsAssigned)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
