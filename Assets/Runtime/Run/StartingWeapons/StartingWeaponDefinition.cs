using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public enum StartingWeaponAttack
    {
        Melee = 0,
        Bow = 1,
    }

    [CreateAssetMenu(
        fileName = "StartingWeapon",
        menuName = "Action Platformer/Run/Starting Weapon")]
    public sealed class StartingWeaponDefinition : ScriptableObject
    {
        [SerializeField]
        private string id = "shortsword";

        [SerializeField]
        private string displayName;

        [SerializeField]
        [TextArea]
        private string description;

        [SerializeField]
        private float damage = 14f;

        [SerializeField]
        private float activeDuration = 0.12f;

        [SerializeField]
        private float recoveryDuration = 0.23f;

        [SerializeField]
        private Vector3 hitboxSize = new(2f, 1.6f, 1.5f);

        [SerializeField]
        private float hitboxForwardOffset = 1.3f;

        [SerializeField]
        private float impactShake;

        [SerializeField]
        private StartingWeaponAttack attack = StartingWeaponAttack.Melee;

        [SerializeField]
        private float maxDrawSeconds = 0.75f;

        [SerializeField]
        private float minDamageFraction = 0.35f;

        [SerializeField]
        private float minArrowSpeed = 8f;

        [SerializeField]
        private float maxArrowSpeed = 24f;

        [SerializeField]
        private float arrowLifetime = 0.6f;

        [SerializeField]
        private GameObject bowPrefab;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.Id : this.displayName;

        public string Description => this.description ?? string.Empty;

        public float Damage => this.damage;

        public float ActiveDuration => this.activeDuration;

        public float RecoveryDuration => this.recoveryDuration;

        public Vector3 HitboxSize => this.hitboxSize;

        public float HitboxForwardOffset => this.hitboxForwardOffset;

        public float ImpactShake => this.impactShake;

        public StartingWeaponAttack Attack => this.attack;

        public float MaxDrawSeconds => this.maxDrawSeconds;

        public float MinDamageFraction => this.minDamageFraction;

        public float MinArrowSpeed => this.minArrowSpeed;

        public float MaxArrowSpeed => this.maxArrowSpeed;

        public float ArrowLifetime => this.arrowLifetime;

        public GameObject BowPrefab => this.bowPrefab;
    }
}
