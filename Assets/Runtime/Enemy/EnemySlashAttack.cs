using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Periodically activates a forward melee slash that damages any <see cref="IHasHealth"/> hit.
    /// </summary>
    public class EnemySlashAttack : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private float interval = 2f;

        [SerializeField]
        private float activeDuration = 0.2f;

        [SerializeField]
        private float damage = 10f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.25f, 1.25f, 1f);

        [SerializeField]
        private Vector3 hitboxLocalOffset = new(0.9f, 1f, 0f);

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private CharacterMovementController movement;

        [SerializeField]
        private GameObject slashVisual;

        private SlashAttackScheduler scheduler;
        private readonly HashSet<EntityId> hitThisSlash = new();

        public bool IsSlashing => this.scheduler != null && this.scheduler.IsActive;

        private void Awake()
        {
            this.scheduler = new SlashAttackScheduler(this.interval * Random.Range(0.4f, 1f));

            if (this.movement == null)
            {
                this.movement = this.GetComponent<CharacterMovementController>();
            }

            if (this.slashVisual != null)
            {
                this.slashVisual.SetActive(false);
            }
        }

        private void Update()
        {
            this.scheduler.Tick(Time.deltaTime, this.interval, this.activeDuration);

            if (this.scheduler.JustActivated)
            {
                this.hitThisSlash.Clear();
                this.ShowSlashVisual(true);
                Debug.Log($"[EnemySlashAttack] {this.name} slash start facing={this.GetFacingSign()}", this);
            }

            if (this.scheduler.JustDeactivated)
            {
                this.ShowSlashVisual(false);
                Debug.Log($"[EnemySlashAttack] {this.name} slash end", this);
            }

            if (this.IsSlashing)
            {
                this.UpdateSlashVisualTransform();
                this.ApplyHits();
            }
        }

        private void ShowSlashVisual(bool visible)
        {
            if (this.slashVisual == null)
            {
                return;
            }

            if (visible)
            {
                this.UpdateSlashVisualTransform();
            }

            this.slashVisual.SetActive(visible);
        }

        private void UpdateSlashVisualTransform()
        {
            if (this.slashVisual == null)
            {
                return;
            }

            var facing = this.GetFacingSign();
            var offset = this.hitboxLocalOffset;
            offset.x *= facing;
            this.slashVisual.transform.localPosition = offset;
        }

        private void ApplyHits()
        {
            var center = this.GetHitboxCenter();
            var halfExtents = this.hitboxSize * 0.5f;
            var count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                var col = HitBuffer[i];
                if (col == null || col.transform.root == this.transform.root)
                {
                    continue;
                }

                var hasHealth = col.GetComponentInParent<IHasHealth>();
                if (hasHealth == null || hasHealth.Health == null)
                {
                    continue;
                }

                if (col.GetComponentInParent<EnemyDeath>() != null)
                {
                    continue;
                }

                if (hasHealth is not Object unityObject)
                {
                    continue;
                }

                if (!this.hitThisSlash.Add(unityObject.GetEntityId()))
                {
                    continue;
                }

                hasHealth.Health.TakeDamage(this, this.damage, null);
                Debug.Log(
                    $"[EnemySlashAttack] {this.name} hit {col.name} for {this.damage}",
                    this);
            }
        }

        private int GetFacingSign()
        {
            if (this.movement != null)
            {
                return this.movement.FacingSign >= 0 ? 1 : -1;
            }

            return 1;
        }

        private Vector3 GetHitboxCenter()
        {
            var facing = this.GetFacingSign();
            var offset = this.hitboxLocalOffset;
            offset.x *= facing;
            return this.transform.TransformPoint(offset);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = this.IsSlashing ? Color.red : new Color(1f, 0.4f, 0.1f, 0.35f);
            Gizmos.DrawWireCube(this.GetHitboxCenter(), this.hitboxSize);
        }
    }
}
