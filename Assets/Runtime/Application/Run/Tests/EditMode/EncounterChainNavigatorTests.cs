using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class EncounterChainNavigatorTests
    {
        private EncounterChainDefinition CreateDefinition()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Home),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Boss", RoomType.Boss),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Hub", RoomType.Home),
            });
            return definition;
        }

        [Test]
        public void Bind_StartsAtHubAndClearsFlags()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));

            Assert.That(navigator.CurrentChainIndex, Is.EqualTo(0));
            Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(-1));
            Assert.That(navigator.BossEncounterReached, Is.False);
            Assert.That(navigator.PendingPostVictoryReanchor, Is.False);
        }

        [Test]
        public void ComputeWireTargetIndex_ReturnsNextOrMinusOne()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));

            Assert.That(navigator.ComputeWireTargetIndex(), Is.EqualTo(1));

            navigator.CommitAdvance(4);
            Assert.That(navigator.ComputeWireTargetIndex(), Is.EqualTo(-1));
        }

        [Test]
        public void CommitAdvance_OntoBoss_SetsBossEncounterReached()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));

            navigator.CommitAdvance(2);

            Assert.That(navigator.CurrentChainIndex, Is.EqualTo(2));
            Assert.That(navigator.BossEncounterReached, Is.True);
        }

        [Test]
        public void IsHubExitGateTarget_WhenWiringHubToGate()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));
            navigator.SetWireTarget(1);

            Assert.That(navigator.IsHubExitGateTarget(), Is.True);
        }

        [Test]
        public void CanAdvanceDuringWalkout_RequiresBossAndTrackerEnded()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));
            navigator.CommitAdvance(2);

            Assert.That(navigator.CanAdvanceDuringWalkout(3, trackerHasEnded: false), Is.False);
            Assert.That(navigator.CanAdvanceDuringWalkout(3, trackerHasEnded: true), Is.True);
            Assert.That(navigator.CanAdvanceDuringWalkout(4, trackerHasEnded: true), Is.True);
        }

        [Test]
        public void OnRunEndedVictory_EnablesTrailingHubCatchUp()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));
            navigator.CommitAdvance(3);
            navigator.OnRunEndedVictory();

            Assert.That(navigator.PendingPostVictoryReanchor, Is.True);
            Assert.That(navigator.IsTrailingHubCatchUpEligible(), Is.True);
        }

        [Test]
        public void Reanchor_ResetsToStartHub()
        {
            var navigator = new EncounterChainNavigator();
            var definition = this.CreateDefinition();
            navigator.Bind(new EncounterChain(definition));
            navigator.CommitAdvance(2);
            navigator.OnRunEndedVictory();

            navigator.Reanchor(definition);

            Assert.That(navigator.CurrentChainIndex, Is.EqualTo(0));
            Assert.That(navigator.BossEncounterReached, Is.False);
            Assert.That(navigator.PendingPostVictoryReanchor, Is.False);
        }
    }
}
