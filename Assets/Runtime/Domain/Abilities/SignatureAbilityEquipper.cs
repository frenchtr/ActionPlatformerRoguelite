using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Swaps the caster's active ability for a catalog prefab. Equipping the id already active does nothing.
    /// </summary>
    public static class SignatureAbilityEquipper
    {
        public static bool Equip(
            AbilityCasterModule caster,
            SignatureAbilityCatalog catalog,
            string requestedId)
        {
            if (caster == null)
            {
                return false;
            }

            caster.Initialize();

            var id = catalog != null
                ? catalog.ResolveId(requestedId)
                : SignatureAbilityIds.Normalize(requestedId);

            if (caster.ActiveAbility != null
                && string.Equals(caster.EquippedAbilityId, id, System.StringComparison.Ordinal))
            {
                return false;
            }

            if (catalog != null && catalog.TryGet(id, out var entry) && entry.AbilityPrefab != null)
            {
                var instance = Object.Instantiate(entry.AbilityPrefab, caster.AbilitiesRoot);
                instance.name = entry.AbilityPrefab.name;
                var ability = instance.GetComponent<Ability>()
                    ?? instance.GetComponentInChildren<Ability>(true);
                if (ability == null)
                {
                    DestroyInstance(instance);
                    return false;
                }

                var identity = ability.GetComponent<SignatureAbilityIdentity>()
                    ?? ability.gameObject.AddComponent<SignatureAbilityIdentity>();
                identity.Assign(id);
                ability.AutoBindFromSiblings();
                caster.AdoptAbility(ability);
                return true;
            }

            if (string.Equals(id, SignatureAbilityIds.Pulse, System.StringComparison.Ordinal))
            {
                caster.EnsureSignaturePulse();
                return caster.ActiveAbility != null
                    && string.Equals(caster.EquippedAbilityId, SignatureAbilityIds.Pulse, System.StringComparison.Ordinal);
            }

            return false;
        }

        private static void DestroyInstance(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(instance);
            }
            else
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
