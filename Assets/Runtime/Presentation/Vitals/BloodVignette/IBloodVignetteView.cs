namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.BloodVignette
{
    public interface IBloodVignetteView
    {
        void AnimateTo(float percentage);

        void SetTo(float percentage);

        /// <summary>
        /// Fade the beat pulse up, on top of the health-curve alpha.
        /// </summary>
        void PulseIn();

        /// <summary>
        /// Fade the beat pulse back to the health-curve alpha.
        /// </summary>
        void PulseOut();
    }
}
