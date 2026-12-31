using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// One-shot expanding sphere flash for signature ability casts.
    /// </summary>
    public static class SignatureAbilityPulseFeedback
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static void Play(Vector3 center, float radius, Color color, float duration)
        {
            duration = Mathf.Max(0.05f, duration);
            radius = Mathf.Max(0.01f, radius);

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SignatureAbilityPulseFeedback";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            go.transform.localScale = Vector3.one * 0.15f;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            var material = CreatePulseMaterial(color);
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            var endScale = Vector3.one * (radius * 2f);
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

        private static Material CreatePulseMaterial(Color color)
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
            // Keep opaque so the flash reads clearly in greybox / URP without transparent setup.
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
    }
}
