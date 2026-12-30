using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core
{
    [ExecuteAlways]
    public class SyncMeshCollider : MonoBehaviour
    {
        [SerializeField]
        private MeshFilter sourceMeshFilter;
        [SerializeField]
        private MeshCollider targetMeshCollider;

        private void Reset()
        {
            this.sourceMeshFilter = this.GetComponentInChildren<MeshFilter>();
            this.targetMeshCollider = this.GetComponentInChildren<MeshCollider>();
        }

        private void OnEnable()
        {
            this.Sync();
        }

        private void OnValidate()
        {
            this.Sync();
        }

        private void LateUpdate()
        {
            this.Sync();
        }

        private void Sync()
        {
            if (this.sourceMeshFilter == null || this.targetMeshCollider == null)
            {
                return;
            }

            var sourceMesh = this.sourceMeshFilter.sharedMesh;

            if (this.targetMeshCollider.sharedMesh == sourceMesh)
            {
                return;
            }

            this.targetMeshCollider.sharedMesh = sourceMesh;
        }
    }
}
