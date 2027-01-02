using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Applies Stunned for the grapple duration. A live Stunned Condition keeps
    /// the longer remaining time when stun lands again.
    /// </summary>
    public sealed class StunEffect : Effect
    {
        private readonly IConditionTemplate stunned;
        private readonly float duration;

        public StunEffect(EffectPayload payload, IConditionTemplate stunned, float duration)
            : base(payload)
        {
            this.stunned = stunned;
            this.duration = duration;
        }

        public static void Apply(
            GameObject target,
            IConditionTemplate stunned,
            IEffectSource source,
            GameObject originator,
            float duration)
        {
            if (target == null || stunned == null || duration <= 0f)
            {
                return;
            }

            EnsureBank(target);
            var payload = new EffectPayload(target, source, originator);
            new StunEffect(payload, stunned, duration).Invoke();
        }

        protected override void InvokeEffect()
        {
            if (this.stunned == null || this.duration <= 0f)
            {
                return;
            }

            var hostObject = this.ResolveHostObject();
            var bank = this.Host?.ConditionBank ?? EnsureBank(hostObject);
            if (bank == null)
            {
                return;
            }

            var alreadyLive = bank.Count(this.stunned) > 0;
            var applied = bank.Apply(
                this.stunned,
                this.Source,
                this.ResolveOriginator(),
                this.Payload.Magnitude);
            if (applied == null)
            {
                return;
            }

            applied.Time = alreadyLive
                ? Mathf.Max(applied.Time, this.duration)
                : this.duration;
        }

        private GameObject ResolveHostObject()
        {
            if (this.Host?.HostComponent != null)
            {
                return this.Host.HostComponent.gameObject;
            }

            return this.Payload.Subject as GameObject;
        }

        private GameObject ResolveOriginator()
        {
            if (this.Payload.Originator != null)
            {
                return this.Payload.Originator;
            }

            return (this.Source as IGameObjectEffectSource)?.GameObject;
        }

        private static ConditionBank EnsureBank(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            var bank = host.GetComponent<ConditionBank>()
                ?? host.GetComponentInParent<ConditionBank>()
                ?? host.GetComponentInChildren<ConditionBank>(true);
            if (bank == null)
            {
                bank = host.AddComponent<ConditionBank>();
            }

            return bank;
        }
    }
}
