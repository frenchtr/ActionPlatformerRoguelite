using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Per-cast (or per-channel) working state passed through the ability pipeline.
    /// </summary>
    public sealed class AbilityContext
    {
        public AbilityContext()
        {
            this.Targets = new List<IHasHealth>(8);
            this.ExcludedTargets = new HashSet<IHasHealth>();
        }

        public GameObject Owner { get; set; }

        public Ability Ability { get; set; }

        public AbilityCasterModule Caster { get; set; }

        public AbilityPhase Phase { get; set; }

        public string CancelReason { get; set; }

        /// <summary>0–1 charge level from charge triggers; press triggers leave this at 1.</summary>
        public float ChargeLevel { get; set; } = 1f;

        /// <summary>Left/right stick input during an aim window, in [-1, 1].</summary>
        public float MoveInput { get; set; }

        public AimData AimData { get; set; }

        public List<IHasHealth> Targets { get; }

        public HashSet<IHasHealth> ExcludedTargets { get; }

        public int HopIndex { get; set; }

        public int ChannelTickIndex { get; set; }

        public float FalloffMultiplier { get; set; } = 1f;

        public bool WasCancelled { get; set; }

        public void ResetForCast(Ability ability, AbilityCasterModule caster, GameObject owner)
        {
            this.Ability = ability;
            this.Caster = caster;
            this.Owner = owner;
            this.Phase = AbilityPhase.Idle;
            this.CancelReason = null;
            this.WasCancelled = false;
            this.ChargeLevel = 1f;
            this.MoveInput = 0f;
            this.AimData = default;
            this.Targets.Clear();
            this.ExcludedTargets.Clear();
            this.HopIndex = 0;
            this.ChannelTickIndex = 0;
            this.FalloffMultiplier = 1f;
        }
    }
}
