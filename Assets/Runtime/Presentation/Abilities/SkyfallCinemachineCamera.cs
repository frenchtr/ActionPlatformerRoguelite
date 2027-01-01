using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Retargets the Cinemachine Follow target onto the Skyfall landing mark so damping
    /// carries the camera across, then restores the player follow afterwards.
    /// The impact kick uses the camera's impulse source.
    /// </summary>
    public sealed class SkyfallCinemachineCamera : MonoBehaviour, ISkyfallCamera
    {
        [SerializeField]
        private CinemachineCamera virtualCamera;

        [SerializeField]
        private CinemachineImpulseSource impulseSource;

        private Transform originalFollow;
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
                this.hasSavedTargets = true;
            }

            camera.Follow = target;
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
            if (this.impulseSource != null)
            {
                return this.impulseSource;
            }

            var camera = this.ResolveCamera();
            var sources = camera != null
                ? camera.GetComponents<CinemachineImpulseSource>()
                : Object.FindObjectsByType<CinemachineImpulseSource>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None);
            this.impulseSource = PickHeavySource(sources);
            return this.impulseSource;
        }

        private static CinemachineImpulseSource PickHeavySource(CinemachineImpulseSource[] sources)
        {
            if (sources == null || sources.Length == 0)
            {
                return null;
            }

            var best = sources[0];
            var bestDuration = ImpulseDuration(best);
            for (var i = 1; i < sources.Length; i++)
            {
                var duration = ImpulseDuration(sources[i]);
                if (duration > bestDuration)
                {
                    best = sources[i];
                    bestDuration = duration;
                }
            }

            return best;
        }

        private static float ImpulseDuration(CinemachineImpulseSource source)
        {
            return source != null ? source.ImpulseDefinition.ImpulseDuration : 0f;
        }
    }
}
