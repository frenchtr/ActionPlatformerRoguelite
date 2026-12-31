using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    public readonly struct DamagedSignal
    {
        public IDamageSource Source { get; init; }
        public IHasHealth Target { get; init; }
        public float Amount { get; init; }
        public IDamageType Type { get; init; }
    }
}
