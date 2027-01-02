using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Abilities
{
    public static class AbilityPresentationIndex
    {
        public static bool TryGet(string abilityId, out AbilityPresentation presentation)
        {
            presentation = null;
            if (string.IsNullOrEmpty(abilityId))
            {
                return false;
            }

            if (TryGetFrom(Resources.FindObjectsOfTypeAll<AbilityPresentation>(), abilityId, out presentation))
            {
                return true;
            }

            var catalog = Resources.Load<AbilityPresentationCatalog>(AbilityPresentationCatalog.ResourceName);
            return catalog != null && TryGetFrom(catalog.Presentations, abilityId, out presentation);
        }

        private static bool TryGetFrom(
            AbilityPresentation[] loaded,
            string abilityId,
            out AbilityPresentation presentation)
        {
            presentation = null;
            if (loaded == null)
            {
                return false;
            }

            for (var i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].AbilityId == abilityId)
                {
                    presentation = loaded[i];
                    return true;
                }
            }

            return false;
        }
    }
}
