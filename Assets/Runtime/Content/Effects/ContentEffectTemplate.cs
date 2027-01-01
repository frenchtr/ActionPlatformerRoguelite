using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    /// <summary>
    /// Content effect factory that can build from the new payload. The old
    /// <see cref="EffectSituation"/> override stays so Domain callers keep compiling.
    /// </summary>
    public abstract class ContentEffectTemplate : EffectTemplate
    {
        public IEffect Create(EffectPayload payload)
        {
            return this.Create(payload, EffectRank.None);
        }

        public IEffect Create(EffectPayload payload, EffectRank rank)
        {
            return this.Create(EffectPayloadSituations.ToSituation(payload, rank));
        }
    }
}
