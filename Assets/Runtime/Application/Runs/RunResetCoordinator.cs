using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Begin Run reset order. Runs asks each module to reset, then Homes applies
    /// Loadout and Home Upgrades.
    /// </summary>
    public sealed class RunResetCoordinator
    {
        public const string Gold = "Gold";
        public const string Shops = "Shops";
        public const string Boons = "Boons";
        public const string Offerings = "Offerings";
        public const string Experience = "Experience";
        public const string Vitals = "Vitals";
        public const string Homes = "Homes";

        public void ResetForNewRun(
            Action resetGold,
            Action resetShops,
            Action resetBoons,
            Action resetOfferings,
            Action resetExperience,
            Action resetVitals,
            Action applyHomes,
            IList<string> order = null)
        {
            Invoke(Gold, resetGold, order);
            Invoke(Shops, resetShops, order);
            Invoke(Boons, resetBoons, order);
            Invoke(Offerings, resetOfferings, order);
            Invoke(Experience, resetExperience, order);
            Invoke(Vitals, resetVitals, order);
            Invoke(Homes, applyHomes, order);
        }

        private static void Invoke(string name, Action step, IList<string> order)
        {
            order?.Add(name);
            step?.Invoke();
        }
    }
}
