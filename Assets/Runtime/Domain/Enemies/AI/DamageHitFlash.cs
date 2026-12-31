using System.Collections.Generic;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Drives <c>_HitFlash</c> when this entity takes damage. Generic_Basic fades the lit
    /// surface out and an unlit white in, so the body reads as a flat white overlay.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class DamageHitFlash : MonoBehaviour
    {
        public const float DefaultDuration = 0.12f;

        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private Renderer[] renderers;

        [SerializeField]
        private float flashDuration = DefaultDuration;

        private MaterialPropertyBlock propertyBlock;
        private Tween flashTween;

        private ISignalBus Bus => this.signalBus;

        /// <summary>
        /// Enabled renderers under <paramref name="root"/> whose material exposes <c>_HitFlash</c>.
        /// </summary>
        public static Renderer[] Collect(Component root)
        {
            if (root == null)
            {
                return System.Array.Empty<Renderer>();
            }

            var found = root.GetComponentsInChildren<Renderer>(false);
            var matches = new List<Renderer>(found.Length);
            for (var i = 0; i < found.Length; i++)
            {
                var renderer = found[i];
                if (renderer != null && renderer.enabled && UsesHitFlash(renderer))
                {
                    matches.Add(renderer);
                }
            }

            return matches.ToArray();
        }

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            this.renderers = Collect(this);
        }

        /// <summary>
        /// Recollects renderers after a held mesh is swapped in or out.
        /// </summary>
        public void RefreshRenderers()
        {
            this.renderers = Collect(this);
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.StopFlash();
            this.ApplyAmount(0f);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            this.StopFlash();
            this.ApplyAmount(1f);
            if (this.flashDuration <= 0f)
            {
                this.ApplyAmount(0f);
                return;
            }

            this.flashTween = Tween.Custom(
                this,
                1f,
                0f,
                this.flashDuration,
                static (flash, amount) => flash.ApplyAmount(amount),
                Ease.Linear);
        }

        private void StopFlash()
        {
            if (this.flashTween.isAlive)
            {
                this.flashTween.Stop();
            }
        }

        private void ApplyAmount(float amount)
        {
            if (this.renderers == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            for (var i = 0; i < this.renderers.Length; i++)
            {
                var renderer = this.renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(this.propertyBlock);
                this.propertyBlock.SetFloat(HitFlashId, amount);
                renderer.SetPropertyBlock(this.propertyBlock);
            }
        }

        private static bool UsesHitFlash(Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            if (materials == null)
            {
                return false;
            }

            for (var i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material != null && material.HasProperty(HitFlashId))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
