using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public class CrossroadsChooseBranchTests
    {
        [Test]
        public void ChooseBranch_RewritesTheNextCombatSlot()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                definition.SetEntries(
                    new[]
                    {
                        new EncounterChainEntry("Hub", RoomType.Home),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Crossroads", RoomType.Crossroads),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Combat_01", RoomType.Horde),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                    });

                Assert.That(
                    CrossroadsBranchCommand.ChooseBranch(definition, 4, "Elite", RoomType.Elite),
                    Is.True);
                Assert.That(definition.GetEntry(4).SceneName, Is.EqualTo("Elite"));
                Assert.That(definition.GetEntry(4).RoomType, Is.EqualTo(RoomType.Elite));

                var chain = new RunSequence(definition);
                Assert.That(chain.GetSceneName(4), Is.EqualTo("Elite"));
                Assert.That(chain.GetRoomType(4), Is.EqualTo(RoomType.Elite));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void ChooseBranch_RejectsAMissingSceneOrDefinition()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                definition.SetEntries(
                    new[]
                    {
                        new EncounterChainEntry("Crossroads", RoomType.Crossroads),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Combat_01", RoomType.Horde),
                    });

                Assert.That(
                    CrossroadsBranchCommand.ChooseBranch(null, 2, "Shop", RoomType.Shop),
                    Is.False);
                Assert.That(
                    CrossroadsBranchCommand.ChooseBranch(definition, 2, string.Empty, RoomType.Shop),
                    Is.False);
                Assert.That(definition.GetEntry(2).SceneName, Is.EqualTo("Combat_01"));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }
    }
}
