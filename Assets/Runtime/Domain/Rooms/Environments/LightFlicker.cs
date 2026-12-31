
using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments
{
    /// <summary>
    /// Applies organic flickering, color variation, and movement to a light.
    /// </summary>
    public sealed class LightFlicker : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private Light light;

        [Header("Intensity")]
        [Tooltip("Maximum intensity variation as a percentage of base intensity.")]
        [SerializeField, Range(0f, 1f)]
        private float flickerStrength = 0.15f;

        [Tooltip("Speed at which the flicker noise changes.")]
        [SerializeField, Min(0.1f)]
        private float flickerSpeed = 3f;

        [Header("Color")]
        [Tooltip("Maximum color variation from the base light color.")]
        [SerializeField, Range(0f, 1f)]
        private float colorVariation = 0.08f;

        [Tooltip("Color the light shifts toward during flickering.")]
        [SerializeField]
        private Color variationColor = new Color(1f, 0.75f, 0.5f);

        [Header("Movement")]
        [Tooltip("Maximum local position offset.")]
        [SerializeField, Min(0f)]
        private float movementJitter = 0.025f;

        [Tooltip("Speed of light movement.")]
        [SerializeField, Min(0.1f)]
        private float movementSpeed = 2f;

        private Tween flickerTween;

        private float baseIntensity;
        private float noiseOffset;

        private Color baseColor;
        private Vector3 basePosition;

        private void OnEnable()
        {
            if (this.light == null)
            {
                this.light = this.GetComponent<Light>();
            }

            if (this.light == null)
            {
                Debug.LogWarning("LightFlicker requires a Light.", this);
                return;
            }

            this.baseIntensity = this.light.intensity;
            this.baseColor = this.light.color;
            this.basePosition = this.light.transform.localPosition;
            this.noiseOffset = Random.value * 1000f;

            this.flickerTween = Tween.Custom(
                0f,
                1f,
                duration: 1f,
                onValueChange: _ => this.UpdateFlicker(),
                cycles: -1
            );
        }

        private void OnDisable()
        {
            this.flickerTween.Stop();

            if (this.light == null)
            {
                return;
            }

            this.light.intensity = this.baseIntensity;
            this.light.color = this.baseColor;
            this.light.transform.localPosition = this.basePosition;
        }

        private void UpdateFlicker()
        {
            var time = UnityEngine.Time.time * this.flickerSpeed;

            var primary = Mathf.PerlinNoise(this.noiseOffset, time);
            var secondary = Mathf.PerlinNoise(this.noiseOffset + 100f, time * 2.3f);

            var noise = primary * 0.7f + secondary * 0.3f;
            var variation = (noise * 2f - 1f) * this.flickerStrength;

            this.light.intensity = this.baseIntensity * (1f + variation);

            this.UpdateColor(noise);
            this.UpdateMovement();
        }

        private void UpdateColor(float noise)
        {
            var color = Color.Lerp(
                this.baseColor,
                this.variationColor,
                noise * this.colorVariation
            );

            this.light.color = color;
        }

        private void UpdateMovement()
        {
            var time = UnityEngine.Time.time * this.movementSpeed;

            var x = Mathf.PerlinNoise(this.noiseOffset + 200f, time) - 0.5f;
            var y = Mathf.PerlinNoise(this.noiseOffset + 300f, time) - 0.5f;
            var z = Mathf.PerlinNoise(this.noiseOffset + 400f, time) - 0.5f;

            var offset = new Vector3(x, y, z) * (this.movementJitter * 2f);

            this.light.transform.localPosition = this.basePosition + offset;
        }
    }
}
