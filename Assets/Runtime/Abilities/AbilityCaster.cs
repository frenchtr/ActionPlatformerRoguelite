using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public sealed class AbilityCaster
    {
        private readonly AbilityInstance[] slots;

        public AbilityCaster(IReadOnlyList<IAbility> abilities)
        {
            if (abilities == null)
            {
                throw new ArgumentNullException(nameof(abilities));
            }

            this.slots = new AbilityInstance[abilities.Count];
            for (var i = 0; i < abilities.Count; i++)
            {
                var ability = abilities[i] ?? throw new ArgumentException($"Ability at slot {i} is null.", nameof(abilities));
                this.slots[i] = new AbilityInstance(ability);
            }
        }

        public int SlotCount => this.slots.Length;

        public AbilityInstance GetSlot(int index)
        {
            if (index < 0 || index >= this.slots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return this.slots[index];
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < this.slots.Length; i++)
            {
                this.slots[i].Tick(deltaTime);
            }
        }

        public AbilityCastResult TryCast(int slotIndex, in AbilityCastContext context)
        {
            if (slotIndex < 0 || slotIndex >= this.slots.Length)
            {
                return AbilityCastResult.InvalidContext;
            }

            if (context.World == null)
            {
                return AbilityCastResult.InvalidContext;
            }

            var slot = this.slots[slotIndex];
            if (!slot.IsReady)
            {
                return AbilityCastResult.OnCooldown;
            }

            var result = slot.Ability.TryCast(in context);
            if (result == AbilityCastResult.Success)
            {
                slot.BeginCooldown();
            }

            return result;
        }
    }
}
