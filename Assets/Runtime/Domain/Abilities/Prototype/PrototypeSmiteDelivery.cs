using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: each channel tick reserves 1 mana. A stack lands when
    /// reserved mana reaches the stack cost. Incomplete reservation refunds
    /// when the channel ends.
    /// </summary>
    public sealed class PrototypeSmiteDelivery : MonoBehaviour, IAbilityCondition, IAbilityEffect, IAbilityEnd, IManaRestoreSource
    {
        public bool Evaluate(AbilityContext context)
        {
            var owner = context?.Owner;
            var mana = ReadMana(owner);
            return mana != null && (mana.IsFrozen || mana.Current.Value >= PrototypeSmiteRuntime.ManaPerTick);
        }

        public void Apply(AbilityContext context)
        {
            var owner = context?.Owner;
            var bank = PrototypeSmiteRuntime.FindBank(owner);
            if (bank == null || owner == null)
            {
                PrototypeSmiteRuntime.Phase = "failed";
                PrototypeSmiteRuntime.Detail = "no Condition bank on the player";
                return;
            }

            PrototypeSmiteRuntime.ReservedMana += PrototypeSmiteRuntime.ManaPerTick;
            PrototypeSmiteRuntime.Phase = "channeling";
            if (PrototypeSmiteRuntime.ReservedMana + 0.001f < PrototypeSmiteRuntime.ManaPerStack)
            {
                PrototypeSmiteRuntime.Detail =
                    $"reserving {PrototypeSmiteRuntime.ReservedMana:0}/{PrototypeSmiteRuntime.ManaPerStack:0}";
                return;
            }

            PrototypeSmiteRuntime.ReservedMana = 0f;
            bank.Apply(PrototypeSmiteRuntime.Template, owner);
            var stacks = PrototypeSmiteRuntime.CountStacks(owner);
            PrototypeSmiteRuntime.Detail = $"Smite stacks {stacks}";
            PrototypeSmiteGlow.PulseInfuse(owner, stacks);
            PrototypeSmiteAudio.PlayStackLock();
        }

        public void OnEnd(AbilityContext context, bool cancelled)
        {
            this.RefundIfNeeded(context?.Owner);
        }

        public void RefundIfNeeded(GameObject owner)
        {
            PrototypeSmiteRuntime.RefundReserved(owner, this);
        }

        private static IMana ReadMana(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            var hasMana = owner.GetComponent<IHasMana>()
                ?? owner.GetComponentInParent<IHasMana>();
            return hasMana?.Mana;
        }
    }
}
