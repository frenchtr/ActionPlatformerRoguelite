using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Facts about one weapon connection. An arrow impact uses the same shape as a melee hit.
    /// </summary>
    public sealed class WeaponHitQuery
    {
        public float Damage;

        public bool IsArrow;

        public int BodiesHit = 1;

        public bool IsBehind;

        public float Charge = 1f;

        public bool TargetHasAttacked;

        public bool AttackerWasHitThisRoom;

        public float AttackerHealthFraction = 1f;

        public float TargetHealthFraction = 1f;

        public bool IsRiposte;

        public bool FromDashEnd;

        public bool Airborne;

        public bool GroundedSettled = true;

        public bool Moving;

        public bool JustLanded;

        public int NearbyEnemies = 1;

        public IHasHealth Target;

        public bool IsCloaked;

        public bool FromShadowstepStrike;

        public bool FromGrappleStrike;

        public string EquippedAbilityId;

        public bool TargetIsStunned;
    }
}
