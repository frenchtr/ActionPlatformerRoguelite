using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability
{
    /// <summary>
    /// Grows a Rolling Thunder box into place, then fades it out over the time that box stays live.
    /// Lingering overlap queries do not replay it.
    /// </summary>
    public sealed class RollingThunderFeedbackEffect : MonoBehaviour, IAbilityEffect
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Color burstColor = new(1f, 0.84f, 0.4f, 1f);

        [SerializeField]
        private float scaleInDuration = 0.08f;

        public Color BurstColor
        {
            get => this.burstColor;
            set => this.burstColor = value;
        }

        public float ScaleInDuration
        {
            get => this.scaleInDuration;
            set => this.scaleInDuration = Mathf.Max(0.04f, value);
        }

        public void Apply(AbilityContext context)
        {
            var delivery = this.GetComponent<RollingThunderDelivery>();
            if (delivery == null || !delivery.HasCurrentSegment || !delivery.CurrentSegmentJustSpawned)
            {
                return;
            }

            var lifetime = delivery.SegmentLifetime;
            if (lifetime < this.scaleInDuration + 0.05f)
            {
                lifetime = this.scaleInDuration + 0.24f;
            }

            Play(
                delivery.CurrentCenter,
                delivery.CurrentSize,
                this.burstColor,
                this.scaleInDuration,
                lifetime);
        }

        public static void Play(Vector3 center, Vector3 size, Color color, float scaleInDuration, float lifetime)
        {
            scaleInDuration = Mathf.Clamp(scaleInDuration, 0.04f, Mathf.Max(0.04f, lifetime - 0.04f));
            lifetime = Mathf.Max(scaleInDuration + 0.04f, lifetime);
            var fadeDuration = lifetime - scaleInDuration;
            size.x = Mathf.Max(0.05f, size.x);
            size.y = Mathf.Max(0.05f, size.y);
            size.z = Mathf.Max(0.05f, size.z);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RollingThunderFeedback";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            go.transform.localScale = size * 0.2f;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            var material = CreateMaterial(color);
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            Sequence.Create()
                .Chain(Tween.Scale(go.transform, size, scaleInDuration, Ease.OutCubic))
                .Chain(Tween.Custom(
                    1f,
                    0f,
                    fadeDuration,
                    alpha => ApplyAlpha(material, color, alpha),
                    Ease.InQuad))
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

        private static void ApplyAlpha(Material material, Color color, float alpha)
        {
            if (material == null)
            {
                return;
            }

            var tinted = color;
            tinted.a = Mathf.Clamp01(alpha);
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, tinted);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, tinted);
            }

            material.color = tinted;
        }

        private static Material CreateMaterial(Color color)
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
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_AlphaClip", 0f);
                if (material.HasProperty("_AlphaToMask"))
                {
                    material.SetFloat("_AlphaToMask", 0f);
                }

                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.DisableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            return material;
        }
    }
}
