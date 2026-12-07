using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Flashes renderers briefly when the entity receives damage.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class DamageHitFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private Renderer[] renderers;

        [SerializeField]
        private Color flashColor = new(1f, 0.35f, 0.2f, 1f);

        [SerializeField]
        private float flashDuration = 0.12f;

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
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.RestoreColors();
        }

        private void Update()
        {
            if (this.flashRemaining <= 0f)
            {
                return;
            }

            this.flashRemaining -= Time.unscaledDeltaTime;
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

            this.flashRemaining = this.flashDuration;
            for (var i = 0; i < this.renderers.Length; i++)
            {
                this.SetRendererColor(this.renderers[i], this.flashColor);
            }
        }

        private void CacheBaseColors()
        {
            this.baseColors = new Color[this.renderers.Length];
            for (var i = 0; i < this.renderers.Length; i++)
            {
                var r = this.renderers[i];
                if (r == null || r.sharedMaterial == null)
                {
                    this.baseColors[i] = Color.white;
                    continue;
                }

                var material = r.sharedMaterial;
                this.baseColors[i] = material.HasProperty(BaseColorId)
                    ? material.GetColor(BaseColorId)
                    : material.color;
            }
        }

        private void RestoreColors()
        {
            if (this.baseColors == null)
            {
                return;
            }

            for (var i = 0; i < this.renderers.Length; i++)
            {
                this.SetRendererColor(this.renderers[i], this.baseColors[i]);
            }
        }

        private void SetRendererColor(Renderer target, Color color)
        {
            if (target == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            target.SetPropertyBlock(this.propertyBlock);
        }
    }
}
