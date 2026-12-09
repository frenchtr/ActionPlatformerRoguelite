namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Stable ids for authored signature abilities. Empty saves resolve to <see cref="Pulse"/>.
    /// </summary>
    public static class SignatureAbilityIds
    {
        public const string Pulse = "signature-pulse";

        public const string DraftBurst = "draft-burst";

        public static string Normalize(string abilityId)
        {
            return string.IsNullOrEmpty(abilityId) ? Pulse : abilityId;
        }
    }
}
