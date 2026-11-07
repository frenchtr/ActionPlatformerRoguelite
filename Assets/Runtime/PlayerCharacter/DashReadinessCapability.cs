using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class DashReadinessCapability : ICharacterCapability
    {
        private readonly DashModule module;

        public DashReadinessCapability(DashModule module)
        {
            this.module = module;
        }

        public void Tick(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.module.TickReadiness(context);

            if (context.StateMachine != null && context.StateMachine.IsIn<DashState>())
            {
                return;
            }

            if (context.Command.DashDown && this.module.CanStartDash(context))
            {
                context.DashRequested = true;
            }
        }
    }
}
