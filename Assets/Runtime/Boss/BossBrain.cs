using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Auto is not an attack. Requesting it asks the boss to choose for itself.
    /// </summary>
    public enum BossAttackKind
    {
        Slash = 0,
        Slam = 1,
        Charge = 2,
        MultiSlash = 3,
        SlamBarrage = 4,
        Warp = 5,
        JumpSlam = 6,
        Beam = 7,
        Auto = 8,
    }

    /// <summary>
    /// Cycles slash → slam → charge with a gap between attacks. Pure logic for EditMode tests.
    /// </summary>
    public sealed class BossBrain
    {
        private static readonly BossAttackKind[] Sequence =
        {
            BossAttackKind.Slash,
            BossAttackKind.Slam,
            BossAttackKind.Charge,
        };

        private readonly float gapBetweenAttacks;
        private int nextIndex;
        private float gapRemaining;
        private bool waitingForGap;

        public BossAttackKind? PendingAttack { get; private set; }

        public int NextIndex => this.nextIndex;

        public bool IsWaitingForGap => this.waitingForGap;

        public BossBrain(float gapBetweenAttacks = 1.2f, float initialDelay = 1f)
        {
            this.gapBetweenAttacks = Mathf.Max(0f, gapBetweenAttacks);
            this.gapRemaining = Mathf.Max(0f, initialDelay);
            this.waitingForGap = this.gapRemaining > 0f;
        }

        public void Tick(float deltaTime, bool attackBusy)
        {
            this.PendingAttack = null;

            if (attackBusy)
            {
                return;
            }

            if (this.waitingForGap)
            {
                this.gapRemaining -= deltaTime;
                if (this.gapRemaining > 0f)
                {
                    return;
                }

                this.waitingForGap = false;
            }

            this.PendingAttack = Sequence[this.nextIndex];
            this.nextIndex = (this.nextIndex + 1) % Sequence.Length;
            this.waitingForGap = true;
            this.gapRemaining = this.gapBetweenAttacks;
        }

        public void NotifyAttackCompleted()
        {
            // Gap already armed when PendingAttack was issued; keep for explicit hooks.
        }
    }
}
