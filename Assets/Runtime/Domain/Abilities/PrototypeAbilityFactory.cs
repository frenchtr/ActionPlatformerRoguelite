using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>PROTOTYPE builds the four throwaway ability pipelines in code.</summary>
    public static class PrototypeAbilityFactory
    {
        public static Ability Create(string abilityId, Transform parent)
        {
            var go = new GameObject("PROTOTYPE " + abilityId);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.AddComponent<PressTrigger>();
            go.AddComponent<FacingAim>();
            go.AddComponent<ManaCost>().Amount = 75f;

            if (abilityId == PrototypeAbilityRuntime.WaltzId)
            {
                var charges = go.AddComponent<ChargeCost>();
                charges.Configure(3, 8f);
                go.AddComponent<PrototypeWaltzDelivery>();
            }
            else
            {
                go.AddComponent<CooldownCost>().SetDuration(3.5f);
                if (abilityId == PrototypeAbilityRuntime.SkyfallId)
                {
                    go.AddComponent<PrototypeSkyfallDelivery>();
                }
                else if (abilityId == PrototypeAbilityRuntime.GrappleId)
                {
                    go.AddComponent<PrototypeGrappleDelivery>();
                }
                else
                {
                    go.GetComponent<CooldownCost>()?.SetDuration(8f);
                    go.AddComponent<PrototypeShadowstepDelivery>();
                }
            }

            var identity = go.AddComponent<SignatureAbilityIdentity>();
            identity.Assign(abilityId);
            var ability = go.AddComponent<Ability>();
            ability.AutoBindFromSiblings();
            return ability;
        }
    }
}
