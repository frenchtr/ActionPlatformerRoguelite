using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>PROTOTYPE: builds the throwaway Smite Ability in memory.</summary>
    public static class PrototypeSmiteFactory
    {
        public static Ability Create(Transform parent)
        {
            var host = new GameObject("PROTOTYPE Smite");
            if (parent != null)
            {
                host.transform.SetParent(parent, false);
            }

            host.AddComponent<PressTrigger>();
            var charges = host.AddComponent<ChargeCost>();
            charges.Configure(PrototypeSmiteRuntime.MaxCharges, PrototypeSmiteRuntime.RechargeSeconds);
            var mana = host.AddComponent<ManaCost>();
            mana.Amount = PrototypeSmiteRuntime.ManaCost;
            host.AddComponent<SelfAim>();
            host.AddComponent<PrototypeSmiteDelivery>();
            var identity = host.AddComponent<SignatureAbilityIdentity>();
            identity.Assign(PrototypeSmiteIds.AbilityId);
            var ability = host.AddComponent<Ability>();
            ability.AutoBindFromSiblings();
            return ability;
        }
    }
}
