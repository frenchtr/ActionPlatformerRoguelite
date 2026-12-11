using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class InteractLatchStub : CharacterCommandSource
    {
        public CharacterCommand Next;

        protected override CharacterCommand OnConsume()
        {
            return this.Next;
        }
    }
}
