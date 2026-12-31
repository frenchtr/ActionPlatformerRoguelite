using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    public interface IHasMoveSpeed
    {
        IStat MoveSpeed { get; }
    }
}
