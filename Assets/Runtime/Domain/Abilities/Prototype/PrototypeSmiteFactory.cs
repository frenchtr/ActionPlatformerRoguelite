using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>PROTOTYPE: builds the throwaway hold-to-channel Smite Ability in memory.</summary>
    public static class PrototypeSmiteFactory
    {
        public static Ability Create(Transform parent)
        {
            var host = new GameObject("PROTOTYPE Smite");
            if (parent != null)
            {
                host.transform.SetParent(parent, false);
            }

            host.AddComponent<ChannelHoldTrigger>();
            var channel = host.AddComponent<ChannelDelivery>();
            channel.TickInterval = PrototypeSmiteRuntime.ChannelTickSeconds;
            SetTickIntervalUnclamped(channel, PrototypeSmiteRuntime.ChannelTickSeconds);
            host.AddComponent<SelfAim>();
            var infusion = host.AddComponent<PrototypeSmiteDelivery>();
            var cooldown = host.AddComponent<CooldownCost>();
            cooldown.SetDuration(PrototypeSmiteRuntime.CooldownSeconds);
            var identity = host.AddComponent<SignatureAbilityIdentity>();
            identity.Assign(PrototypeSmiteIds.AbilityId);
            var ability = host.AddComponent<Ability>();
            ability.AutoBindFromSiblings();
            var mana = host.AddComponent<ManaCost>();
            mana.Amount = PrototypeSmiteRuntime.ManaPerTick;
            ability.BindChannelTickComponents(
                new MonoBehaviour[] { infusion, mana },
                new MonoBehaviour[] { mana });
            return ability;
        }

        private static void SetTickIntervalUnclamped(ChannelDelivery channel, float seconds)
        {
            var field = typeof(ChannelDelivery).GetField(
                "tickInterval",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(channel, Mathf.Max(0.001f, seconds));
        }
    }
}
