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
    public class RebaseChainOnHubFlowTests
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
        public void ShouldResumeAfterVictory_False_WhenPlayerNotInTrailingHub()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));
            navigator.CommitAdvance(4);
            navigator.OnRunEndedVictory();

            Assert.That(
                RebaseChainOnHubFlow.ShouldResumeAfterVictory(navigator, playerInTrailingHub: false),
                Is.False);
        }

        [Test]
        public void ShouldResumeAfterVictory_True_WhenCatchUpEligibleAfterEarlyEnter()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));

            // Early trailing-Hub enter: commit hub index and clear wire (seam unwired while waiting).
            navigator.CommitAdvance(4);
            navigator.ClearWireTarget();
            navigator.OnRunEndedVictory();

            Assert.That(navigator.IsTrailingHubWireTarget(), Is.False);
            Assert.That(navigator.IsTrailingHubCatchUpEligible(), Is.True);
            Assert.That(
                RebaseChainOnHubFlow.ShouldResumeAfterVictory(navigator, playerInTrailingHub: true),
                Is.True);
        }

        [Test]
        public void ShouldResumeAfterVictory_True_WhenWireStillTargetsTrailingHub()
        {
            var navigator = new EncounterChainNavigator();
            navigator.Bind(new EncounterChain(this.CreateDefinition()));
            navigator.CommitAdvance(3);
            navigator.SetWireTarget(4);
            navigator.OnRunEndedVictory();

            Assert.That(navigator.IsTrailingHubWireTarget(), Is.True);
            Assert.That(
                RebaseChainOnHubFlow.ShouldResumeAfterVictory(navigator, playerInTrailingHub: true),
                Is.True);
        }

        [Test]
        public void ShouldResumeAfterVictory_False_ForNullNavigator()
        {
            Assert.That(
                RebaseChainOnHubFlow.ShouldResumeAfterVictory(null, playerInTrailingHub: true),
                Is.False);
        }
    }
}
