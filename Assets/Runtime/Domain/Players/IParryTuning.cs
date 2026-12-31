namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    public interface IParryTuning
    {
        float ParryRange { get; set; }

        void SetBaseline(float parryRange);

        void ResetTuning();
    }
}