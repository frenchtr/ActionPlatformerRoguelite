using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Clips and strike times for one starting weapon. The int matches
    /// WeaponType on the shared player controller.
    /// </summary>
    public sealed class WeaponAnimationSet : MonoBehaviour
    {
        [SerializeField]
        private int weaponType = CharacterAnimationParameters.KnightWeapon;

        [SerializeField]
        private AnimationClip idle;

        [SerializeField]
        private AnimationClip walkSlow;

        [SerializeField]
        private AnimationClip walk;

        [SerializeField]
        private AnimationClip run;

        [SerializeField]
        private AnimationClip jump;

        [SerializeField]
        private AnimationClip fall;

        [SerializeField]
        private AnimationClip dash;

        [SerializeField]
        private AnimationClip backstep;

        [SerializeField]
        private AnimationClip attack;

        [SerializeField]
        private AnimationClip moveAttack;

        [SerializeField]
        private AnimationClip block;

        [SerializeField]
        private AnimationClip death;

        [SerializeField]
        private float swingStrikeTime;

        [SerializeField]
        private float moveSwingStrikeTime;

        public int WeaponType => this.weaponType;

        public AnimationClip Idle => this.idle;

        public AnimationClip WalkSlow => this.walkSlow;

        public AnimationClip Walk => this.walk;

        public AnimationClip Run => this.run;

        public AnimationClip Jump => this.jump;

        public AnimationClip Fall => this.fall;

        public AnimationClip Dash => this.dash;

        public AnimationClip Backstep => this.backstep;

        public AnimationClip Attack => this.attack;

        public AnimationClip MoveAttack => this.moveAttack;

        public AnimationClip Block => this.block;

        public AnimationClip Death => this.death;

        public float SwingStrikeTime => this.swingStrikeTime;

        public float MoveSwingStrikeTime => this.moveSwingStrikeTime;
    }
}
