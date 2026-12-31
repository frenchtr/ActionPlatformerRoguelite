using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public static class BoonOfferRules
    {
        public static bool Allows(
            IRunHost host,
            IBoon boon,
            int maxStacks,
            WeaponOfferFilter weaponFilter,
            string requiresBoonId,
            VerbLock requiresVerb,
            string[] excludedIds)
        {
            if (!WeaponAllows(host, weaponFilter))
            {
                return false;
            }

            if (maxStacks > 0 && host != null && host.TryGet<IBoonStacks>(out var stacks) && stacks.Count(boon) >= maxStacks)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(requiresBoonId) && !OwnsId(host, requiresBoonId))
            {
                return false;
            }

            if (requiresVerb != VerbLock.None
                && host != null
                && host.TryGet<IBoonRules>(out var rules)
                && rules.IsLocked(requiresVerb))
            {
                return false;
            }

            return !OwnsAny(host, excludedIds);
        }

        public static void Note(IRunHost host, IBoon boon, int maxStacks)
        {
            if (host == null || boon == null)
            {
                return;
            }

            _ = maxStacks;
            if (host.TryGet<IBoonStacks>(out var stacks))
            {
                stacks.Note(boon);
            }
        }

        public static int StackCount(IRunHost host, IBoon boon)
        {
            if (host == null || boon == null || !host.TryGet<IBoonStacks>(out var stacks))
            {
                return 0;
            }

            return stacks.Count(boon);
        }

        public static bool WeaponAllows(IRunHost host, WeaponOfferFilter filter)
        {
            if (filter == WeaponOfferFilter.Any)
            {
                return true;
            }

            var usesBow = false;
            if (host != null && host.TryGet<IEquippedWeapon>(out var weapon) && weapon != null)
            {
                usesBow = weapon.UsesBow;
            }

            return filter == WeaponOfferFilter.BowOnly ? usesBow : !usesBow;
        }

        public static bool OwnsId(IRunHost host, string id)
        {
            if (string.IsNullOrEmpty(id) || host == null || !host.TryGet<IRelicInventory>(out var inventory))
            {
                return false;
            }

            var relics = inventory.Relics;
            for (var i = 0; i < relics.Count; i++)
            {
                if (relics[i] != null && relics[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool OwnsAny(IRunHost host, string[] ids)
        {
            if (ids == null || ids.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < ids.Length; i++)
            {
                if (OwnsId(host, ids[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
