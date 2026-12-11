namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityCooldown
    {
        bool IsReady { get; }
        float Remaining { get; }
        float Duration { get; }

        /// <summary>
        /// 1 when ready, 0 just after cast, rising toward 1 as cooldown elapses.
        /// </summary>
        float GetReadyPercentage();
    }
}
