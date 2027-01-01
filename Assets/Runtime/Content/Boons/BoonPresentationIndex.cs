using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Finds the authored presentation asset for a boon template.
    /// </summary>
    public static class BoonPresentationIndex
    {
        public static bool TryGet(IBoonTemplate template, out BoonPresentation presentation)
        {
            presentation = null;
            if (template == null)
            {
                return false;
            }

            if (TryGetFrom(Resources.FindObjectsOfTypeAll<BoonPresentation>(), template, out presentation))
            {
                return true;
            }

            var catalog = Resources.Load<BoonPresentationCatalog>(BoonPresentationCatalog.ResourceName);
            if (catalog != null
                && TryGetFrom(catalog.Presentations, template, out presentation))
            {
                return true;
            }

            return false;
        }

        private static bool TryGetFrom(
            BoonPresentation[] loaded,
            IBoonTemplate template,
            out BoonPresentation presentation)
        {
            presentation = null;
            if (loaded == null)
            {
                return false;
            }

            for (var i = 0; i < loaded.Length; i++)
            {
                var candidate = loaded[i];
                if (candidate != null && ReferenceEquals(candidate.Template, template))
                {
                    presentation = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
