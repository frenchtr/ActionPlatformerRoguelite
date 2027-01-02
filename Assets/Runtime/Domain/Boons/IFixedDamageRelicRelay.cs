using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Player-owned relic triggers that deal fixed damage through Effects.
    /// </summary>
    public interface IFixedDamageRelicRelay
    {
        bool HasDashDamage { get; }

        void Register(
            FixedDamageTrigger trigger,
            EffectTemplate damageEffect,
            float radius,
            float quietSeconds,
            bool scaleByDeltaTime,
            IEffectSource source);

        bool TryApplyDashHit(IHasHealth target, IDamageSource dashSource);

        void NoteWeaponHit();

        void NoteAbilityHit(IHasHealth target);

        void Clear();
    }
}
