using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Abilities
{
    public sealed class FakeHasHealth : IHasHealth
    {
        public FakeHasHealth(float maximum)
        {
            this.Health = new HealthModel(this, null, maximum);
            this.Health.Reset();
        }

        public IHealth Health { get; }
    }
}
