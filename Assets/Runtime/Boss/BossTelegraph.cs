using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Shows a tinted box mesh as a wind-up telegraph for boss attacks.
    /// </summary>
    public sealed class BossTelegraph : MonoBehaviour
    {
        [SerializeField]
        private Transform visual;

        [SerializeField]
        private Renderer visualRenderer;

        [SerializeField]
        private Color slashColor = new(1f, 0.72f, 0.12f, 0.55f);

        [SerializeField]
        private Color slamColor = new(1f, 0.18f, 0.12f, 0.6f);

        [SerializeField]
        private Color chargeColor = new(0.15f, 0.8f, 1f, 0.55f);

        [SerializeField]
        private float pulseScale = 1.08f;

        [SerializeField]
        private float pulseDuration = 0.35f;

        private MaterialPropertyBlock propertyBlock;
        private Tween pulseTween;
        private Vector3 shownSize;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            if (this.visual == null)
            {
                this.visual = this.transform;
            }

            if (this.visualRenderer == null)
            {
                this.visualRenderer = this.GetComponentInChildren<Renderer>();
            }

            this.Hide();
        }

        public void Show(Vector3 worldCenter, Vector3 size, BossAttackKind kind)
        {
            if (this.visual == null)
            {
                return;
            }

            this.StopPulse();
            this.shownSize = size;
            this.visual.gameObject.SetActive(true);
            this.visual.position = worldCenter;
            this.visual.localScale = size;
            this.ApplyColor(this.ColorFor(kind));
            this.StartPulse();
        }

        /// <summary>
        /// Backward-compatible show using slash amber.
        /// </summary>
        public void Show(Vector3 worldCenter, Vector3 size)
        {
            this.Show(worldCenter, size, BossAttackKind.Slash);
        }

        public void Hide()
        {
            this.StopPulse();
            if (this.visual != null)
            {
                this.visual.gameObject.SetActive(false);
            }
        }

        private Color ColorFor(BossAttackKind kind) => kind switch
        {
            BossAttackKind.Slash => this.slashColor,
            BossAttackKind.Slam => this.slamColor,
            BossAttackKind.Charge => this.chargeColor,
            _ => this.slashColor,
        };

        private void StartPulse()
        {
            if (this.visual == null || this.pulseDuration <= 0f)
            {
                return;
            }

            var peak = this.shownSize * this.pulseScale;
            this.pulseTween = Tween.Scale(this.visual, peak, this.pulseDuration, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
        }

        private void StopPulse()
        {
            if (this.pulseTween.isAlive)
            {
                this.pulseTween.Stop();
            }
        }

        private void ApplyColor(Color color)
        {
            if (this.visualRenderer == null)
            {
                return;
            }

            this.visualRenderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            this.visualRenderer.SetPropertyBlock(this.propertyBlock);
        }

        private void OnDisable()
        {
            this.StopPulse();
        }
    }
}
