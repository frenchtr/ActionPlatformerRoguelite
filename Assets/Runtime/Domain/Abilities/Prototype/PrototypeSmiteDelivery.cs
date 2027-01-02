using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: each channel tick adds one Smite stack.
    /// Denied when the next tick cannot pay mana.
    /// </summary>
    public sealed class PrototypeSmiteDelivery : MonoBehaviour, IAbilityCondition, IAbilityEffect
    {
        public bool Evaluate(AbilityContext context)
        {
            var owner = context?.Owner;
            var mana = ReadMana(owner);
            return mana != null && (mana.IsFrozen || mana.Current.Value >= PrototypeSmiteRuntime.ManaCost);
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

            bank.Apply(PrototypeSmiteRuntime.Template, owner);
            var stacks = PrototypeSmiteRuntime.CountStacks(owner);
            PrototypeSmiteRuntime.Phase = "channeling";
            PrototypeSmiteRuntime.Detail = $"Smite stacks {stacks}";
            PrototypeSmiteGlow.PulseInfuse(owner, stacks);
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
