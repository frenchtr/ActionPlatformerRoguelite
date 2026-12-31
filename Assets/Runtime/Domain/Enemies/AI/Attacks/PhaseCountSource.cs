using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Which <see cref="CombatPhaseProfile"/> count a chained verb reads.
    /// </summary>
    public enum PhaseCountSource
    {
        Fixed = 0,
        ComboSwipes = 1,
        BarrageZones = 2,
        BeamSweeps = 3,
        JumpSlams = 4,
    }

    public static class PhaseCounts
    {
        public static int Resolve(PhaseCountSource source, bool useProfile, CombatPhaseProfile profile, int fixedCount)
        {
            if (!useProfile || profile == null || source == PhaseCountSource.Fixed)
            {
                return fixedCount;
            }

            return source switch
            {
                PhaseCountSource.ComboSwipes => profile.ComboSwipes,
                PhaseCountSource.BarrageZones => profile.BarrageZones,
                PhaseCountSource.BeamSweeps => profile.BeamSweeps,
                PhaseCountSource.JumpSlams => profile.JumpSlams,
                _ => fixedCount,
            };
        }
    }
}
