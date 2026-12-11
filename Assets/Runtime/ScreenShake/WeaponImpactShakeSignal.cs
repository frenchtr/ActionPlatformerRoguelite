using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
{
    /// <summary>
    /// Extra camera kick when a weapon connects. Force is the impulse scale,
    /// separate from the damage-scaled hit shake.
    /// </summary>
    public readonly struct WeaponImpactShakeSignal
    {
        public IDamageSource Source { get; init; }

        public IHasHealth Target { get; init; }

        public float Force { get; init; }
    }
}
