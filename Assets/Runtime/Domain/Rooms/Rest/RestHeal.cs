namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest
{
    /// <summary>
    /// Pure Rest restore rules shared by the interactable and EditMode tests.
    /// </summary>
    public static class RestHeal
    {
        public const float HealthFractionOfMaximum = 0.25f;

        public const float ManaFractionOfMaximum = 1f;

        public static float HealthAmountForMaximum(float maximum)
        {
            if (maximum <= 0f)
            {
                return 0f;
            }

            return maximum * HealthFractionOfMaximum;
        }

        public static float ManaAmountForMaximum(float maximum)
        {
            if (maximum <= 0f)
            {
                return 0f;
            }

            return maximum * ManaFractionOfMaximum;
        }
    }
}
