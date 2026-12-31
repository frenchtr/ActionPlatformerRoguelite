using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Retargets the active Cinemachine camera onto the Skyfall landing mark and restores
    /// the player camera afterwards. The impact kick uses the camera's impulse source.
    /// </summary>
    public sealed class SkyfallCinemachineCamera : MonoBehaviour, ISkyfallCamera
    {
        [SerializeField]
        private CinemachineCamera virtualCamera;

        [SerializeField]
        private CinemachineImpulseSource impulseSource;

        private Transform originalFollow;
        private Transform originalLookAt;
        private bool hasSavedTargets;

        public void Follow(Transform target)
        {
            if (target == null)
            {
                return;
            }

            var camera = this.ResolveCamera();
            if (camera == null)
            {
                return;
            }

            if (!this.hasSavedTargets)
            {
                this.originalFollow = camera.Follow;
                this.originalLookAt = camera.LookAt;
                this.hasSavedTargets = true;
            }

            camera.Follow = target;
            camera.LookAt = target;
        }

        public void Restore()
        {
            if (!this.hasSavedTargets)
            {
                return;
            }

            var camera = this.ResolveCamera();
            if (camera != null)
            {
                camera.Follow = this.originalFollow;
                camera.LookAt = this.originalLookAt;
            }

            this.hasSavedTargets = false;
        }

        public void Kick(float force)
        {
            var source = this.ResolveImpulseSource();
            if (source == null)
            {
                return;
            }

            source.GenerateImpulseWithVelocity(new Vector3(0f, -Mathf.Max(0.01f, force), 0f));
        }

        private CinemachineCamera ResolveCamera()
        {
            if (this.virtualCamera == null)
            {
                this.virtualCamera = Object.FindFirstObjectByType<CinemachineCamera>();
            }

            return this.virtualCamera;
        }

        private CinemachineImpulseSource ResolveImpulseSource()
        {
            if (this.impulseSource == null)
            {
                var camera = this.ResolveCamera();
                this.impulseSource = camera != null
                    ? camera.GetComponent<CinemachineImpulseSource>()
                    : Object.FindFirstObjectByType<CinemachineImpulseSource>();
            }

            return this.impulseSource;
        }
    }
}
