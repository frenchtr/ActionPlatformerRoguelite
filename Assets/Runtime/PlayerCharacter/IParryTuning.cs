namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IParryTuning
    {
        float ParryRange { get; set; }

        void SetBaseline(float parryRange);

        void ResetTuning();
    }
}