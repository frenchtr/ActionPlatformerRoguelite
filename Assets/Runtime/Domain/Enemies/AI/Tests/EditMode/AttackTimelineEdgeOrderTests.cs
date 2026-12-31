using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class AttackTimelineEdgeOrderTests
    {
        [Test]
        public void ActiveEnter_ClearsHitSet_ThenPublishesActive_ThenEnters()
        {
            var hits = new HashSet<int> { 42 };
            var timeline = new AttackTimeline(new TelegraphAttackScheduler(), hits);
            var order = new List<string>();

            timeline.Host.MinTelegraphDuration = () => 0.25f;
            timeline.Host.OnActiveEnter = () =>
            {
                order.Add(hits.Count == 0 ? "enter-after-clear" : "enter-with-hits");
            };
            timeline.Host.PhasePublished = signal =>
            {
                if (signal.Phase != AttackExecutionPhase.Active)
                {
                    return;
                }

                order.Add(hits.Count == 0 ? "publish-after-clear" : "publish-with-hits");
                Assert.That(signal.MoveId, Is.EqualTo(CombatMoveId.GroundSlam));
            };
            timeline.Host.MoveId = () => CombatMoveId.GroundSlam;

            timeline.BeginScheduledAttack(0.25f, 0.2f, 0.3f);
            timeline.Tick(0.25f);

            Assert.That(hits, Is.Empty);
            Assert.That(timeline.Scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(order, Is.EqualTo(new[] { "publish-after-clear", "enter-after-clear" }));
        }

        [Test]
        public void Completion_CanRestartInTheSameCall()
        {
            var hits = new HashSet<int>();
            var timeline = new AttackTimeline(new TelegraphAttackScheduler(), hits);
            var restarts = 0;

            timeline.Host.MinTelegraphDuration = () => 0.25f;
            timeline.Host.OnActiveTick = _ => hits.Add(99);
            timeline.Host.OnCompleted = () =>
            {
                restarts++;
                if (restarts == 1)
                {
                    timeline.BeginScheduledAttack(0.25f, 0.1f, 0.1f);
                }
            };

            timeline.BeginScheduledAttack(0.25f, 0.1f, 0f);
            timeline.Tick(0.25f);
            Assert.That(timeline.Scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(hits, Does.Contain(99));
            Assert.That(restarts, Is.EqualTo(0));

            timeline.Tick(0.1f);

            Assert.That(restarts, Is.EqualTo(1));
            Assert.That(timeline.Scheduler.IsBusy, Is.True);
            Assert.That(timeline.Scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
            Assert.That(hits, Is.Empty);
        }
    }
}
