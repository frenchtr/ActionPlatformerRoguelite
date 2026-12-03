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
        private Color beamColor = new(0.8f, 0.25f, 1f, 0.5f);

        [SerializeField]
        private float pulseScale = 1.08f;

        [SerializeField]
        private float pulseDuration = 0.35f;

        private readonly System.Collections.Generic.List<Transform> extras = new();
        private readonly System.Collections.Generic.List<Renderer> extraRenderers = new();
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
            this.shownSize = ParentCompensated(this.visual, size);
            this.visual.gameObject.SetActive(true);
            this.visual.position = worldCenter;
            this.visual.localScale = this.shownSize;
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

        /// <summary>
        /// Repositions an already-shown telegraph without restarting its pulse.
        /// </summary>
        public void MoveTo(Vector3 worldCenter)
        {
            if (this.visual == null || !this.visual.gameObject.activeSelf)
            {
                return;
            }

            this.visual.position = worldCenter;
        }

        public void Hide()
        {
            this.StopPulse();
            if (this.visual != null)
            {
                this.visual.gameObject.SetActive(false);
            }

            this.HideExtras();
        }

        /// <summary>
        /// Shows an additional static marker (used for multi-zone attacks). Index 0 is the first extra.
        /// </summary>
        public void ShowExtra(int index, Vector3 worldCenter, Vector3 size, Color color)
        {
            if (this.visual == null || this.visual == this.transform)
            {
                return;
            }

            while (this.extras.Count <= index)
            {
                this.CreateExtra();
            }

            var extra = this.extras[index];
            extra.gameObject.SetActive(true);
            extra.position = worldCenter;
            extra.localScale = ParentCompensated(extra, size);
            this.ApplyColorTo(this.extraRenderers[index], color);
        }

        public void HideExtras()
        {
            for (var i = 0; i < this.extras.Count; i++)
            {
                if (this.extras[i] != null)
                {
                    this.extras[i].gameObject.SetActive(false);
                }
            }
        }

        public Color GetColor(BossAttackKind kind)
        {
            return this.ColorFor(kind);
        }

        private void CreateExtra()
        {
            var clone = Object.Instantiate(this.visual.gameObject, this.visual.parent);
            clone.name = "TelegraphExtra";
            var colliders = clone.GetComponentsInChildren<Collider>();
            for (var i = 0; i < colliders.Length; i++)
            {
                Object.Destroy(colliders[i]);
            }

            clone.SetActive(false);
            this.extras.Add(clone.transform);
            this.extraRenderers.Add(clone.GetComponentInChildren<Renderer>());
        }

        private Color ColorFor(BossAttackKind kind) => kind switch
        {
            BossAttackKind.Slash => this.slashColor,
            BossAttackKind.MultiSlash => this.slashColor,
            BossAttackKind.Slam => this.slamColor,
            BossAttackKind.SlamBarrage => this.slamColor,
            BossAttackKind.JumpSlam => this.slamColor,
            BossAttackKind.Charge => this.chargeColor,
            BossAttackKind.Warp => this.chargeColor,
            BossAttackKind.Beam => this.beamColor,
            _ => this.slashColor,
        };

        private static Vector3 ParentCompensated(Transform target, Vector3 worldSize)
        {
            var parent = target.parent;
            if (parent == null)
            {
                return worldSize;
            }

            var parentScale = parent.lossyScale;
            return new Vector3(
                worldSize.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                worldSize.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                worldSize.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
        }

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
            this.ApplyColorTo(this.visualRenderer, color);
        }

        private void ApplyColorTo(Renderer target, Color color)
        {
            if (target == null)
            {
                return;
            }

            target.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            target.SetPropertyBlock(this.propertyBlock);
        }

        private void OnDisable()
        {
            this.StopPulse();
        }
    }
}
