namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    public interface IAbilityCooldownIndicatorView
    {
        /// <summary>
        /// 1 = ready, 0 = just cast / full cooldown remaining.
        /// </summary>
        void AnimateTo(float readyPercentage);

        void SetTo(float readyPercentage);

        void SetClockDim(AbilityClockDim dim);

        void SetChargeCountVisible(bool visible);

        void SetChargeCount(int charges);

        /// <summary>
        /// Swaps the icon for a staged ability: 2 for Stage 2, otherwise Stage 1.
        /// </summary>
        void SetStageIcon(int stage);
    }
}
