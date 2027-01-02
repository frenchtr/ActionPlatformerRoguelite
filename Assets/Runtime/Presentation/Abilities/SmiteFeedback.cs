using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Owns Smite Weapon glow and charge audio for the equipped Ability.
    /// </summary>
    public sealed class SmiteFeedback : MonoBehaviour, ISmiteFeedback
    {
        private SmiteGlow glow;
        private SmiteAudio audio;
        private SmiteInfusion infusion;

        public void SetCharging(bool charging, int stacks, float reservedMana, bool refunded, bool interrupted)
        {
            this.EnsureParts();
            var owner = this.ResolveOwner();
            if (interrupted)
            {
                this.audio.Interrupt();
            }
            else
            {
                this.audio.SetCharging(charging, stacks, reservedMana, refunded, interrupted);
            }

            this.glow.Refresh(owner, stacks, charging);
        }

        public void PlayStackLock(int stacks)
        {
            this.EnsureParts();
            this.audio.PlayStackLock();
            this.glow.PlayStackLock(this.ResolveOwner(), stacks);
        }

        public void PlayDumpAudio(int stacks)
        {
            this.EnsureParts();
            this.audio.PlayHit(stacks);
        }

        public void PlayDumpHit(Vector3 worldPosition, int stacks)
        {
            this.EnsureParts();
            this.glow.PlayHitSpark(worldPosition, stacks);
            this.glow.Refresh(this.ResolveOwner(), SmiteRules.CountStacks(this.ResolveOwner()), charging: false);
        }

        private void LateUpdate()
        {
            this.EnsureParts();
            this.infusion ??= this.GetComponent<SmiteInfusion>();
            var owner = this.ResolveOwner();
            var stacks = SmiteRules.CountStacks(owner);
            var charging = this.infusion != null && this.infusion.IsChanneling;
            if (!charging && stacks <= 0)
            {
                this.glow.Clear();
                return;
            }

            this.glow.Refresh(owner, stacks, charging);
        }

        private void OnDisable()
        {
            this.glow?.Clear();
            this.audio?.Interrupt();
        }

        private void EnsureParts()
        {
            this.glow ??= this.GetComponent<SmiteGlow>() ?? this.gameObject.AddComponent<SmiteGlow>();
            this.audio ??= this.GetComponent<SmiteAudio>() ?? this.gameObject.AddComponent<SmiteAudio>();
        }

        private GameObject ResolveOwner()
        {
            var caster = this.GetComponentInParent<AbilityCasterModule>();
            return caster != null ? caster.gameObject : this.gameObject;
        }
    }
}
