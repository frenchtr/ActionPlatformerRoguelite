using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// One-shot flash of the forward hit volume. The cube matches the box that deals damage.
    /// </summary>
    public sealed class ForwardBurstFeedbackEffect : MonoBehaviour, IAbilityEffect
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Color burstColor = new(0.93f, 0.36f, 0.42f, 1f);

        [SerializeField]
        private float burstDuration = 0.16f;

        public void Apply(AbilityContext context)
        {
            if (context?.Owner == null)
            {
                return;
            }

            var resolver = this.GetComponent<ForwardBoxResolver>();
            if (resolver == null)
            {
                return;
            }

            var facing = context.AimData.Direction.x < 0f ? -1f : 1f;
            var volume = resolver.ResolveVolume(context.Owner.transform.position, facing);
            Play(volume.Center, volume.Size, this.burstColor, this.burstDuration);
        }

        public static void Play(Vector3 center, Vector3 size, Color color, float duration, string objectName = "ArcFeedback")
        {
            duration = Mathf.Max(0.05f, duration);
            size.x = Mathf.Max(0.05f, size.x);
            size.y = Mathf.Max(0.05f, size.y);
            size.z = Mathf.Max(0.05f, size.z);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = string.IsNullOrEmpty(objectName) ? "ArcFeedback" : objectName;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(center, Quaternion.identity);
            var start = size;
            start.x *= 0.2f;
            go.transform.localScale = start;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            var material = CreateMaterial(color);
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            Tween.Scale(go.transform, size, duration, Ease.OutCubic)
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
            return material;
        }
    }
}
