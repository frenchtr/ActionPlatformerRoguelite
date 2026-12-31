using Unity.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// How a stuck enemy can leave the geometry that stopped it.
    /// <see cref="None"/> means the enemy knows it is blocked and no jump or climb will clear it.
    /// </summary>
    [BlackboardEnum]
    public enum StuckEscape
    {
        None = 0,
        JumpOver = 1,
        JumpOnto = 2,
        JumpAcross = 3,
        DoubleJump = 4,
        WallClimb = 5,
    }
}
