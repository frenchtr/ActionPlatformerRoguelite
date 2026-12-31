using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Thin marker along facing. Its length is the distance the current charge would travel.
    /// </summary>
    public sealed class BowDrawFeedback : MonoBehaviour
    {
        [SerializeField]
        private float holdShakeForce = 0.1f;

        [SerializeField]
        private float holdShakeInterval = 0.09f;

        private Transform marker;

        private float holdShakeDebt;

        public bool IsShowing => this.marker != null && this.marker.gameObject.activeSelf;

        public int MaxHoldShakes { get; private set; }

        public int ReleaseShakes { get; private set; }

        public float LastShakeForce { get; private set; }

        public float ShownLength => this.marker != null && this.marker.gameObject.activeSelf
            ? this.marker.localScale.x
            : 0f;

        public void Present(int facingSign, float deltaTime)
        {
            var trigger = this.GetComponent<ChargeOnHoldTrigger>();
            var shot = this.GetComponent<BowShot>();
            if (trigger == null || shot == null || !trigger.IsHolding)
            {
                this.holdShakeDebt = 0f;
                this.Hide();
                return;
            }

            this.PulseHoldShake(trigger, deltaTime);
            this.EnsureMarker();
            var range = Mathf.Lerp(shot.MinSpeed, shot.MaxSpeed, trigger.ChargeLevel) * shot.Lifetime;
            var length = Mathf.Max(0.05f, range);
            var sign = facingSign < 0 ? -1f : 1f;
            this.marker.localScale = new Vector3(length, 0.06f, 0.06f);
            this.marker.localPosition = new Vector3(sign * length * 0.5f, 1f, 0f);
            this.marker.gameObject.SetActive(true);
        }

        private void PulseHoldShake(ChargeOnHoldTrigger trigger, float deltaTime)
        {
            var charge = Mathf.Clamp01(trigger.ChargeLevel);
            if (charge <= 0f)
            {
                this.holdShakeDebt = 0f;
                return;
            }

            this.holdShakeDebt += Mathf.Max(0f, deltaTime);
            var interval = Mathf.Max(0.02f, this.holdShakeInterval);
            if (this.holdShakeDebt < interval)
            {
                return;
            }

            this.holdShakeDebt = 0f;
            this.MaxHoldShakes++;
            this.PublishShake(this.holdShakeForce * charge);
        }

        /// <summary>One charge-scaled kick when the arrow leaves the string.</summary>
        public void ReleaseImpulse(float charge)
        {
            var force = this.holdShakeForce * Mathf.Clamp01(charge);
            this.LastShakeForce = force;
            if (force <= 0f)
            {
                return;
            }

            this.ReleaseShakes++;
            this.PublishShake(force);
        }

        private void PublishShake(float force)
        {
            this.LastShakeForce = force;
            var shake = this.GetComponent<ImpactShakeEffect>();
            var bus = shake != null ? shake.Bus : null;
            if (bus == null || force <= 0f)
            {
                return;
            }

            bus.Publish(new WeaponImpactShakeSignal
            {
                Source = this.GetComponentInParent<WeaponModule>(),
                Target = this.GetComponentInParent<IHasHealth>(),
                Force = force,
            });
        }

        private void Hide()
        {
            if (this.marker != null)
            {
                this.marker.gameObject.SetActive(false);
            }
        }

        private void EnsureMarker()
        {
            if (this.marker != null)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Draw";
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && shader != null)
            {
                renderer.sharedMaterial = new Material(shader)
                {
                    color = new Color(0.95f, 0.86f, 0.45f, 0.85f),
                };
            }

            go.transform.SetParent(this.transform, false);
            this.marker = go.transform;
        }
    }
}
