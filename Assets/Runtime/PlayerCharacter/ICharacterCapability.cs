namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface ICharacterCapability
    {
        void Tick(CharacterSimulationContext context, ref UnityEngine.Vector3 velocity);
    }
}
