namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public interface IExperienceBarView
    {
        bool IsCelebratingLevelUp { get; }

        /// <summary>
        /// Snaps the gain trail forward to XP that has been granted and not yet poured.
        /// </summary>
        void ReserveGain(float percentage);

        /// <summary>
        /// Tweens the solid fill. During a level-up celebration this stores the settle percentage.
        /// </summary>
        void ReleaseFill(float percentage);

        void AnimateTo(float percentage);
        void AnimateLevelUp(float settlePercentage);
        void SetTo(float percentage);
        void SetLevel(int level);
    }
}
