using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: Ability spends its costs, then adds one Smite stack.
    /// Denied at max stacks so a full infusion is dumped before another charge is spent.
    /// </summary>
    public sealed class PrototypeSmiteDelivery : MonoBehaviour, IAbilityDelivery, IAbilityCondition, IAbilityEffect
    {
        public bool Evaluate(AbilityContext context)
        {
            var owner = context?.Owner;
            return PrototypeSmiteRuntime.CountStacks(owner) < PrototypeSmiteRuntime.MaxStacks;
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            applyEffects?.Invoke();
            onComplete?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
        }

        public void Stop(AbilityContext context)
        {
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
            PrototypeSmiteRuntime.Phase = "infused";
            PrototypeSmiteRuntime.Detail = $"Smite stacks {stacks}/{PrototypeSmiteRuntime.MaxStacks}";
            PrototypeSmiteGlow.PulseInfuse(owner, stacks);
        }
    }
}
