using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Feeds left/right patrol commands into <see cref="CharacterMovementController"/>.
    /// Stops walking while a slash is active.
    /// </summary>
    public class EnemyPatrolBrain : CharacterCommandSource
    {
        [SerializeField]
        private float patrolHalfWidth = 3f;

        [SerializeField]
        private EnemySlashAttack slashAttack;

        private PatrolMovement patrol;
        private float originX;

        public int FacingSign => this.patrol?.FacingSign ?? 1;

        private void Awake()
        {
            this.originX = this.transform.position.x;
            this.patrol = new PatrolMovement();

            if (this.slashAttack == null)
            {
                this.slashAttack = this.GetComponent<EnemySlashAttack>();
            }
        }

        public override CharacterCommand Consume()
        {
            this.patrol.Tick(this.transform.position.x, this.originX, this.patrolHalfWidth);

            var moveX = 0f;
            if (this.slashAttack == null || !this.slashAttack.IsSlashing)
            {
                moveX = this.patrol.FacingSign;
            }

            return new CharacterCommand
            {
                MoveX = moveX,
            };
        }
    }
}
