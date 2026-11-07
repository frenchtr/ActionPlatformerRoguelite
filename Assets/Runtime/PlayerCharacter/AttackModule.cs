using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class AttackModule : CharacterModule, IDamageSource
    {
        [SerializeField]
        private float damage = 20f;

        [SerializeField]
        private float cooldown = 0.35f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 1.4f, 1f);

        [SerializeField]
        private float hitboxForwardOffset = 0.9f;

        [SerializeField]
        private float hitboxHeightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool drawHitboxGizmo = true;

        private IHasHealth selfHealth;
        private AttackCapability capability;

        public float Damage => this.damage;
        public float Cooldown => this.cooldown;
        public Vector3 HitboxSize => this.hitboxSize;
        public float HitboxForwardOffset => this.hitboxForwardOffset;
        public float HitboxHeightOffset => this.hitboxHeightOffset;
        public LayerMask HitMask => this.hitMask;

        public bool IsAttacking { get; private set; }

        private void Awake()
        {
            this.selfHealth = this.GetComponent<IHasHealth>();
        }

        public override void Register(CharacterStateMachine machine)
        {
            this.capability = new AttackCapability(this, this.transform, this.selfHealth);
            machine.AddCapability(this.capability);
        }

        public void NotifyAttacking(bool attacking)
        {
            this.IsAttacking = attacking;
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            var facing = 1f;
            foreach (Transform child in this.transform)
            {
                if (child.name != "GFX")
                {
                    continue;
                }

                facing = child.localScale.x < 0f ? -1f : 1f;
                break;
            }

            var center = this.transform.position
                + (Vector3.up * this.hitboxHeightOffset)
                + (Vector3.right * facing * this.hitboxForwardOffset);

            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
            Gizmos.DrawCube(center, this.hitboxSize);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(center, this.hitboxSize);
        }
    }
}
