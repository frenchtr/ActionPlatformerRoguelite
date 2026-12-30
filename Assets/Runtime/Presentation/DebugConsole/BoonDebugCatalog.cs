#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    public static class BoonDebugCatalog
    {
        public static bool TryResolve(string query, out IBoon offering, out string error)
        {
            return BoonAssetIndex.TryResolve(query, out offering, out error);
        }

        public static string Describe(string filter)
        {
            var loaded = CollectLoaded();
            loaded.Sort(CompareById);
            var needle = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim();
            var sb = new StringBuilder();
            var any = false;
            for (var i = 0; i < loaded.Count; i++)
            {
                var offering = loaded[i];
                var id = BoonIds.Of(offering);
                var displayName = offering.DisplayName ?? string.Empty;
                if (needle != null
                    && id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0
                    && displayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (!any)
                {
                    sb.Append("boons:");
                    any = true;
                }

                sb.Append('\n').Append(id).Append(" [").Append(offering.Kind).Append("] ").Append(displayName);
            }

            return any ? sb.ToString() : "boons: (none)";
        }

        private static List<IBoon> CollectLoaded()
        {
            return BoonAssetIndex.Collect();
        }

        private static int CompareById(IBoon left, IBoon right)
        {
            return string.Compare(BoonIds.Of(left), BoonIds.Of(right), StringComparison.OrdinalIgnoreCase);
        }
    }
}
#endif
