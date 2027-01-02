using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Divine charge and dump SFX, synthesized from the Smite look-and-feel recipes.
    /// Charge mix sits under the hit.
    /// </summary>
    public sealed class SmiteAudio : MonoBehaviour
    {
        private AudioSource oneShot;
        private AudioSource hold;
        private AudioClip startClip;
        private AudioClip holdClip;
        private AudioClip releaseClip;
        private AudioClip refundClip;
        private AudioClip lockClip;
        private AudioClip hitClip;
        private bool holding;

        public bool IsHolding => this.holding;

        public void SetCharging(bool charging, int stacks, float reserved, bool refunded, bool interrupted)
        {
            this.EnsureSources();
            if (charging)
            {
                if (!this.holding)
                {
                    this.oneShot.PlayOneShot(this.startClip, 0.48f);
                    this.hold.pitch = 1f;
                    this.hold.volume = 0.24f;
                    this.hold.Play();
                    this.holding = true;
                }

                var rise = stacks + (reserved / SmiteRules.ManaPerStack);
                this.hold.pitch = 1f + (0.045f * rise);
                this.hold.volume = 0.22f + (0.02f * Mathf.Min(rise, 6f));
                return;
            }

            if (!this.holding)
            {
                return;
            }

            this.StopHold();
            if (interrupted)
            {
                return;
            }

            if (refunded)
            {
                this.oneShot.PlayOneShot(this.refundClip, 0.4f);
            }
            else
            {
                this.oneShot.PlayOneShot(this.releaseClip, 0.46f);
            }
        }

        public void Interrupt()
        {
            if (!this.holding)
            {
                return;
            }

            this.StopHold();
        }

        public void PlayStackLock()
        {
            this.EnsureSources();
            this.oneShot.PlayOneShot(this.lockClip, 0.32f);
        }

        public void PlayHit(int stacks)
        {
            this.EnsureSources();
            var volume = Mathf.Clamp(0.78f + (0.04f * stacks), 0.78f, 1f);
            this.oneShot.PlayOneShot(this.hitClip, volume);
        }

        private void Awake()
        {
            this.EnsureSources();
        }

        private void StopHold()
        {
            this.hold.Stop();
            this.holding = false;
        }

        private void EnsureSources()
        {
            if (this.oneShot != null)
            {
                return;
            }

            this.oneShot = this.gameObject.AddComponent<AudioSource>();
            this.oneShot.playOnAwake = false;
            this.oneShot.spatialBlend = 0f;
            this.hold = this.gameObject.AddComponent<AudioSource>();
            this.hold.playOnAwake = false;
            this.hold.loop = true;
            this.hold.spatialBlend = 0f;
            this.startClip = BuildStart();
            this.holdClip = BuildHold();
            this.releaseClip = BuildRelease();
            this.refundClip = BuildRefund();
            this.lockClip = BuildLock();
            this.hitClip = BuildHit();
            this.hold.clip = this.holdClip;
        }

        private static AudioClip BuildStart()
        {
            return Build("Smite Charge Start", 0.38f, (t, n) =>
            {
                var env = AttackRelease(t, n, 0.04f, 0.18f);
                var rise = Mathf.Lerp(196f, 392f, t / n);
                var tone = Sine(rise, t) * 0.45f
                    + Sine(rise * 1.5f, t) * 0.22f
                    + Sine(rise * 2f, t) * 0.12f;
                var shimmer = Noise(t) * 0.06f * (t / n);
                return (tone + shimmer) * env;
            });
        }

        private static AudioClip BuildHold()
        {
            const float seconds = 1f;
            return Build("Smite Charge Hold", seconds, (t, n) =>
            {
                var trem = 0.82f + (0.18f * Mathf.Sin(2f * Mathf.PI * 4f * t));
                var choir = Sine(196f, t) * 0.28f
                    + Sine(247f, t) * 0.22f
                    + Sine(294f, t) * 0.18f
                    + Sine(392f, t) * 0.12f
                    + Sine(494f, t) * 0.06f;
                var air = Noise(t) * 0.035f;
                return (choir + air) * trem * 0.7f;
            });
        }

        private static AudioClip BuildRelease()
        {
            return Build("Smite Charge Release", 0.42f, (t, n) =>
            {
                var env = Mathf.Exp(-4.2f * t);
                var fall = Mathf.Lerp(523f, 262f, t / n);
                var bell = Sine(fall, t) * 0.4f
                    + Sine(fall * 2f, t) * 0.16f
                    + Sine(784f, t) * 0.1f * Mathf.Exp(-6f * t);
                return bell * env;
            });
        }

        private static AudioClip BuildRefund()
        {
            return Build("Smite Charge Refund", 0.28f, (t, n) =>
            {
                var env = AttackRelease(t, n, 0.02f, 0.16f);
                var fall = Mathf.Lerp(330f, 196f, t / n);
                return (Sine(fall, t) * 0.28f + Noise(t) * 0.04f) * env;
            });
        }

        private static AudioClip BuildLock()
        {
            return Build("Smite Stack Lock", 0.22f, (t, n) =>
            {
                var env = Mathf.Exp(-9f * t);
                return (Sine(659f, t) * 0.28f + Sine(988f, t) * 0.12f) * env;
            });
        }

        private static AudioClip BuildHit()
        {
            return Build("Smite Hit", 0.95f, (t, n) =>
            {
                var thump = Sine(Mathf.Lerp(102f, 34f, Mathf.Clamp01(t / 0.14f)), t)
                    * Mathf.Exp(-9.5f * t)
                    * 0.9f;
                var crack = Noise(t) * Mathf.Exp(-30f * t) * 0.5f;

                var surgeDelay = Mathf.Clamp01((t - 0.03f) / 0.12f);
                var surgeRelease = Mathf.Exp(-2.3f * Mathf.Max(0f, t - 0.15f));
                var surgeEnv = surgeDelay * surgeRelease;
                var brightness = Mathf.Lerp(0.25f, 1f, surgeDelay);
                var wash = (Noise(t * 1.6f) * 0.58f) + (Noise(t * 3.8f) * 0.32f * brightness);
                var body = Sine(Mathf.Lerp(58f, 42f, t / n), t) * 0.34f;
                var surge = (wash + body) * surgeEnv;

                var tail = Noise(t * 0.65f) * Mathf.Clamp01((t - 0.12f) / 0.1f) * Mathf.Exp(-3.2f * t) * 0.16f;
                return thump + crack + surge + tail;
            });
        }

        private static AudioClip Build(string name, float seconds, System.Func<float, float, float> sample)
        {
            const int rate = 44100;
            var count = Mathf.CeilToInt(seconds * rate);
            var data = new float[count];
            var duration = count / (float)rate;
            for (var i = 0; i < count; i++)
            {
                var t = i / (float)rate;
                data[i] = Mathf.Clamp(sample(t, duration), -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float hz, float t)
        {
            return Mathf.Sin(2f * Mathf.PI * hz * t);
        }

        private static float Noise(float t)
        {
            var n = Mathf.Sin(t * 127.1f) * 43758.5453f;
            return ((n - Mathf.Floor(n)) * 2f) - 1f;
        }

        private static float AttackRelease(float t, float duration, float attack, float release)
        {
            var a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
            var r = release <= 0f ? 1f : Mathf.Clamp01((duration - t) / release);
            return a * r;
        }
    }
}
