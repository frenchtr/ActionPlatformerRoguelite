namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface ICharacterState
    {
        ICharacterState Parent { get; }

        void Enter(CharacterSimulationContext context);

        void Update(CharacterSimulationContext context, ref UnityEngine.Vector3 velocity);

        void Exit(CharacterSimulationContext context);
    }
}
