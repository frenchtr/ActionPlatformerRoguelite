using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Coordinates attack tokens, horizontal flanking/perimeter slot offsets, and ally health
    /// summaries for registered <see cref="SquadMemberSensor"/> instances in a room or wave.
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SquadCoordinator : MonoBehaviour
    {
        [SerializeField]
        [Min(1)]
        private int maxSimultaneousAttackers = 2;

        [SerializeField]
        [Min(0.25f)]
        private float slotSpacing = 1.6f;

        private readonly List<SquadMemberSensor> members = new();
        private readonly List<SquadMemberSensor> livingScratch = new();

        public int MaxSimultaneousAttackers
        {
            get => this.maxSimultaneousAttackers;
            set => this.maxSimultaneousAttackers = Mathf.Max(1, value);
        }

        public float SlotSpacing
        {
            get => this.slotSpacing;
            set => this.slotSpacing = Mathf.Max(0.25f, value);
        }

        public int RegisteredCount => this.members.Count;

        public void Register(SquadMemberSensor member)
        {
            if (member == null)
            {
                return;
            }

            if (!this.members.Contains(member))
            {
                this.members.Add(member);
            }

            member.AttachCoordinator(this);
            this.RefreshAssignments();
        }

        public void Unregister(SquadMemberSensor member)
        {
            if (member == null)
            {
                return;
            }

            if (this.members.Remove(member))
            {
                if (member.Coordinator == this)
                {
                    member.DetachCoordinator();
                }

                this.RefreshAssignments();
            }
        }

        private void Update()
        {
            this.RefreshAssignments();
        }

        public void RefreshAssignments()
        {
            this.livingScratch.Clear();

            for (var i = this.members.Count - 1; i >= 0; i--)
            {
                var member = this.members[i];
                if (member == null)
                {
                    this.members.RemoveAt(i);
                    continue;
                }

                if (member.isActiveAndEnabled && member.IsAlive)
                {
                    this.livingScratch.Add(member);
                }
            }

            if (this.livingScratch.Count == 0)
            {
                return;
            }

            this.livingScratch.Sort(CompareByProximity);

            var count = this.livingScratch.Count;
            var tokenBudget = Mathf.Max(1, this.maxSimultaneousAttackers);

            for (var i = 0; i < count; i++)
            {
                var member = this.livingScratch[i];
                var hasToken = i < tokenBudget;

                float slotOffset;
                if (count == 1)
                {
                    slotOffset = 0f;
                }
                else
                {
                    var ring = (i / 2) + 1;
                    var sign = (i % 2 == 0) ? -1f : 1f;
                    slotOffset = sign * ring * this.slotSpacing;
                }

                var lowestAllyRatio = 1f;
                GameObject supportTarget = null;
                for (var j = 0; j < count; j++)
                {
                    if (j == i)
                    {
                        continue;
                    }

                    var ally = this.livingScratch[j];
                    var ratio = ally.HealthRatio;
                    if (supportTarget == null || ratio < lowestAllyRatio)
                    {
                        lowestAllyRatio = ratio;
                        supportTarget = ally.gameObject;
                    }
                }

                member.SetSquadState(
                    hasAttackToken: hasToken,
                    assignedSlotOffset: slotOffset,
                    livingAllyCount: count - 1,
                    lowestAllyHealthRatio: lowestAllyRatio,
                    supportTarget: supportTarget);
            }
        }

        private static int CompareByProximity(SquadMemberSensor a, SquadMemberSensor b)
        {
            var cmp = a.DistanceToPlayer.CompareTo(b.DistanceToPlayer);
            return cmp != 0 ? cmp : a.GetEntityId().CompareTo(b.GetEntityId());
        }
    }
}
