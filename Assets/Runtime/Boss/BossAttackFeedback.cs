using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Low-cost active-phase cues: hitbox mesh, body tint, slam flash, charge trail.
    /// </summary>
    public sealed class BossAttackFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Transform activeVisual;

        [SerializeField]
        private Renderer activeRenderer;

        [SerializeField]
        private Renderer[] bodyRenderers;

        [SerializeField]
        private Color slashActiveColor = new(1f, 0.7f, 0.15f, 0.85f);

        [SerializeField]
        private Color slamActiveColor = new(1f, 0.2f, 0.15f, 0.9f);

        [SerializeField]
        private Color chargeActiveColor = new(0.2f, 0.85f, 1f, 0.85f);

        [SerializeField]
        private Color beamActiveColor = new(0.85f, 0.3f, 1f, 0.85f);

        [SerializeField]
        private float bodyTintStrength = 0.55f;

        [SerializeField]
        private float slamFlashDuration = 0.12f;

        [SerializeField]
        private float slamFlashScale = 1.45f;

        [SerializeField]
        private float chargeTrailInterval = 0.05f;

        private MaterialPropertyBlock propertyBlock;
        private Color[] bodyBaseColors;
        private Material activeMaterial;
        private float chargeTrailCooldown;
        private bool activeShown;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();

            if (this.activeVisual == null)
            {
                var existing = this.transform.Find("ActiveVisual");
                if (existing != null)
                {
                    this.activeVisual = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "ActiveVisual";
                    Object.Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(this.transform, false);
                    this.activeVisual = go.transform;
                }
            }

            if (this.activeRenderer == null)
            {
                this.activeRenderer = this.activeVisual.GetComponent<Renderer>();
            }

            if (this.bodyRenderers == null || this.bodyRenderers.Length == 0)
            {
                this.bodyRenderers = this.GetComponentsInChildren<Renderer>();
            }

            this.CacheBodyColors();
            this.EnsureActiveMaterial();
            this.HideActive();
        }

        public void ShowActive(Vector3 worldCenter, Vector3 size, BossAttackKind kind)
        {
            if (this.activeVisual == null)
            {
                return;
            }

            var color = this.ColorFor(kind);
            this.activeVisual.gameObject.SetActive(true);
            this.activeVisual.position = worldCenter;
            var parentScale = this.activeVisual.parent != null ? this.activeVisual.parent.lossyScale : Vector3.one;
            this.activeVisual.localScale = new Vector3(
                size.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                size.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                size.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
            this.ApplyRendererColor(this.activeRenderer, color);
            this.TintBody(color);
            this.activeShown = true;
            this.chargeTrailCooldown = 0f;

            if (kind == BossAttackKind.Slam || kind == BossAttackKind.JumpSlam || kind == BossAttackKind.SlamBarrage)
            {
                this.PlaySlamFlash(worldCenter, size);
            }
        }

        public void TickChargeTrail(Vector3 worldCenter, Vector3 size)
        {
            if (!this.activeShown)
            {
                return;
            }

            this.chargeTrailCooldown -= Time.deltaTime;
            if (this.chargeTrailCooldown > 0f)
            {
                return;
            }

            this.chargeTrailCooldown = this.chargeTrailInterval;
            this.SpawnTrailSegment(worldCenter, size, this.chargeActiveColor);
        }

        public void HideActive()
        {
            if (this.activeVisual != null)
            {
                this.activeVisual.gameObject.SetActive(false);
            }

            this.RestoreBodyColors();
            this.activeShown = false;
        }

        private Color ColorFor(BossAttackKind kind) => kind switch
        {
            BossAttackKind.Slash => this.slashActiveColor,
            BossAttackKind.Slam => this.slamActiveColor,
            BossAttackKind.Charge => this.chargeActiveColor,
            BossAttackKind.Warp => this.chargeActiveColor,
            BossAttackKind.SlamBarrage => this.slamActiveColor,
            BossAttackKind.JumpSlam => this.slamActiveColor,
            BossAttackKind.Beam => this.beamActiveColor,
            _ => this.slashActiveColor,
        };

        private void PlaySlamFlash(Vector3 center, Vector3 size)
        {
            var flashSize = size * this.slamFlashScale;
            flashSize.y = Mathf.Max(0.15f, flashSize.y * 0.35f);
            this.SpawnTrailSegment(center, flashSize, this.slamActiveColor, this.slamFlashDuration);
        }

        private void SpawnTrailSegment(Vector3 center, Vector3 size, Color color, float duration = 0.18f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BossAttackTrail";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            go.transform.localScale = size;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            var material = this.CreateUnlitMaterial(color);
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            var endScale = size;
            endScale.x *= 1.15f;
            endScale.z *= 1.15f;
            endScale.y *= 0.35f;
            Tween.Scale(go.transform, endScale, duration, Ease.OutCubic)
                .OnComplete(() =>
                {
                    if (go != null)
                    {
                        Object.Destroy(go);
                    }

                    if (material != null)
                    {
                        Object.Destroy(material);
                    }
                });
        }

        private void EnsureActiveMaterial()
        {
            if (this.activeRenderer == null)
            {
                return;
            }

            this.activeMaterial = this.CreateUnlitMaterial(this.slashActiveColor);
            this.activeRenderer.sharedMaterial = this.activeMaterial;
            this.activeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            this.activeRenderer.receiveShadows = false;
        }

        private Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader);
            var opaque = color;
            opaque.a = 1f;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, opaque);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, opaque);
            }

            material.color = opaque;
            return material;
        }

        private void CacheBodyColors()
        {
            this.bodyBaseColors = new Color[this.bodyRenderers.Length];
            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                var renderer = this.bodyRenderers[i];
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    this.bodyBaseColors[i] = Color.white;
                    continue;
                }

                var material = renderer.sharedMaterial;
                this.bodyBaseColors[i] = material.HasProperty(BaseColorId)
                    ? material.GetColor(BaseColorId)
                    : material.color;
            }
        }

        private void TintBody(Color attackColor)
        {
            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                var tinted = Color.Lerp(this.bodyBaseColors[i], attackColor, this.bodyTintStrength);
                tinted.a = 1f;
                this.ApplyRendererColor(this.bodyRenderers[i], tinted);
            }
        }

        private void RestoreBodyColors()
        {
            if (this.bodyBaseColors == null)
            {
                return;
            }

            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                this.ApplyRendererColor(this.bodyRenderers[i], this.bodyBaseColors[i]);
            }
        }

        private void ApplyRendererColor(Renderer renderer, Color color)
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

        private void OnDestroy()
        {
            if (this.activeMaterial != null)
            {
                Object.Destroy(this.activeMaterial);
            }
        }
    }
}
