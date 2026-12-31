using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.TargetDummy
{
    /// <summary>
    /// Stationary training dummy that flashes when damaged and resets health when emptied
    /// unless <see cref="diesPermanently"/> is set.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    [RequireComponent(typeof(KillableBehaviour))]
    public class TargetDummy : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private Renderer[] renderers;

        [SerializeField]
        private Color flashColor = new(1f, 0.85f, 0.2f, 1f);

        [SerializeField]
        private float flashDuration = 0.12f;

        [SerializeField]
        private bool diesPermanently;

        private MaterialPropertyBlock propertyBlock;
        private Color[] baseColors;
        private float flashRemaining;
        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.renderers == null || this.renderers.Length == 0)
            {
                this.renderers = this.GetComponentsInChildren<Renderer>();
            }

            this.CacheBaseColors();
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<KilledSignal>(this.OnKilled);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<KilledSignal>(this.OnKilled);
            this.RestoreColors();
        }

        private void Update()
        {
            if (this.flashRemaining <= 0f)
            {
                return;
            }

            this.flashRemaining -= UnityEngine.Time.deltaTime;
            if (this.flashRemaining <= 0f)
            {
                this.RestoreColors();
            }
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            this.ApplyFlash();
        }

        private void OnKilled(KilledSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            if (this.diesPermanently)
            {
                return;
            }

            this.healthBehaviour.Health.Reset();
        }

        private void CacheBaseColors()
        {
            this.baseColors = new Color[this.renderers.Length];
            for (var i = 0; i < this.renderers.Length; i++)
            {
                var renderer = this.renderers[i];
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    this.baseColors[i] = Color.white;
                    continue;
                }

                var material = renderer.sharedMaterial;
                this.baseColors[i] = material.HasProperty(BaseColorId)
                    ? material.GetColor(BaseColorId)
                    : material.color;
            }
        }

        private void ApplyFlash()
        {
            this.flashRemaining = this.flashDuration;
            for (var i = 0; i < this.renderers.Length; i++)
            {
                this.SetRendererColor(this.renderers[i], this.flashColor);
            }
        }

        private void RestoreColors()
        {
            for (var i = 0; i < this.renderers.Length; i++)
            {
                this.SetRendererColor(this.renderers[i], this.baseColors[i]);
            }
        }

        private void SetRendererColor(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(this.propertyBlock);
        }
    }
}
