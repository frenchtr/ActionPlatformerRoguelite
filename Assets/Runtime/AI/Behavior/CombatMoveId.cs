using Unity.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [BlackboardEnum]
    public enum CombatMoveId
    {
        None = 0,
        MeleeSlash = 1,
        ChargeAttack = 2,
        GroundSlam = 3,
        LeapSlam = 4,
        SlamBarrage = 5,
        BeamAttack = 6,
        Warp = 7,
        RangedShot = 8,
        FlankStrike = 9,
    }
}
