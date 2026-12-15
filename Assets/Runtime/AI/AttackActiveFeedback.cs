using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Low-cost active-phase combat feedback: active hitbox visual, body tint, slam flash, and charge trail.
    /// </summary>
    public sealed class AttackActiveFeedback : MonoBehaviour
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
                var existing = this.transform.Find("ActiveVisual") ?? this.transform.Find("SlashVisual");
                if (existing != null)
                {
                    this.activeVisual = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "ActiveVisual";
                    Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(this.transform, false);
                    this.activeVisual = go.transform;
                }
            }

            if (this.activeRenderer == null && this.activeVisual != null)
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

        private void OnDisable()
        {
            this.HideActive();
        }

        private void OnDestroy()
        {
            if (this.activeMaterial != null)
            {
                Destroy(this.activeMaterial);
            }
        }

        public void ShowActive(Vector3 worldCenter, Vector3 size, CombatMoveId moveId)
        {
            if (this.activeVisual == null)
            {
                return;
            }

            var color = this.ColorFor(moveId);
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

            if (moveId == CombatMoveId.GroundSlam
                || moveId == CombatMoveId.LeapSlam
                || moveId == CombatMoveId.SlamBarrage)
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

        private Color ColorFor(CombatMoveId moveId) => moveId switch
        {
            CombatMoveId.MeleeSlash => this.slashActiveColor,
            CombatMoveId.GroundSlam => this.slamActiveColor,
            CombatMoveId.LeapSlam => this.slamActiveColor,
            CombatMoveId.SlamBarrage => this.slamActiveColor,
            CombatMoveId.ChargeAttack => this.chargeActiveColor,
            CombatMoveId.Warp => this.chargeActiveColor,
            CombatMoveId.BeamAttack => this.beamActiveColor,
            CombatMoveId.RangedShot => this.chargeActiveColor,
            CombatMoveId.FlankStrike => this.slashActiveColor,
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
            go.name = "AttackTrail";
            Destroy(go.GetComponent<Collider>());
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
                        Destroy(go);
                    }

                    if (material != null)
                    {
                        Destroy(material);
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
                var r = this.bodyRenderers[i];
                if (r == null || r.sharedMaterial == null)
                {
                    this.bodyBaseColors[i] = Color.white;
                    continue;
                }

                var material = r.sharedMaterial;
                this.bodyBaseColors[i] = material.HasProperty(BaseColorId)
                    ? material.GetColor(BaseColorId)
                    : material.color;
            }
        }

        private void TintBody(Color attackColor)
        {
            if (this.bodyBaseColors == null)
            {
                return;
            }

            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                if (this.bodyRenderers[i] == null || ReferenceEquals(this.bodyRenderers[i], this.activeRenderer))
                {
                    continue;
                }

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
                if (this.bodyRenderers[i] == null || ReferenceEquals(this.bodyRenderers[i], this.activeRenderer))
                {
                    continue;
                }

                this.ApplyRendererColor(this.bodyRenderers[i], this.bodyBaseColors[i]);
            }
        }

        private void ApplyRendererColor(Renderer target, Color color)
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
