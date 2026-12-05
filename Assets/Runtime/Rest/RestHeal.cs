namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest
{
    /// <summary>
    /// Pure Rest heal rules shared by the interactable and EditMode tests.
    /// </summary>
    public static class RestHeal
    {
        public const float FractionOfMaximum = 0.25f;

        public static float AmountForMaximum(float maximum)
        {
            if (maximum <= 0f)
            {
                return 0f;
            }

            return maximum * FractionOfMaximum;
        }
    }
}
