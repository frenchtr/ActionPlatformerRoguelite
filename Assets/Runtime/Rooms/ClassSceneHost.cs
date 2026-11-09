using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Spawn anchor inside an additive class scene. The loader parents kitbash prefabs here.
    /// </summary>
    public class ClassSceneHost : MonoBehaviour
    {
        [SerializeField]
        private Transform spawnRoot;

        public Transform SpawnRoot => this.spawnRoot != null ? this.spawnRoot : this.transform;
    }
}
