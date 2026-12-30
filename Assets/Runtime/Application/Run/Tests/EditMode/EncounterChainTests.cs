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
    public class EncounterChainTests
    {
        [Test]
        public void Apr20Cadence_IncludesTeachingHordeAndElite()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Home),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("TeachingHorde", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Combat_01", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Combat_02", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Elite", RoomType.Elite),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Shop", RoomType.Shop),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Combat_03", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Combat_04", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Combat_05", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Boss", RoomType.Boss),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Hub", RoomType.Home),
            });

            var chain = new EncounterChain(definition);

            Assert.That(chain.Count, Is.EqualTo(21));
            Assert.That(chain.StartHubIndex, Is.EqualTo(0));
            Assert.That(chain.TrailingHubIndex, Is.EqualTo(20));
            Assert.That(chain.GetSceneName(2), Is.EqualTo("TeachingHorde"));
            Assert.That(chain.GetRoomType(2), Is.EqualTo(RoomType.Horde));
            Assert.That(chain.GetSceneName(4), Is.EqualTo("Combat_01"));
            Assert.That(chain.FindFirstIndex(RoomType.Elite), Is.EqualTo(8));
            Assert.That(chain.GetSceneName(8), Is.EqualTo("Elite"));
            Assert.That(chain.GetRoomType(8), Is.EqualTo(RoomType.Elite));
            Assert.That(chain.FindFirstIndex(RoomType.Boss), Is.EqualTo(18));
            Assert.That(chain.FindLastIndex(RoomType.Home), Is.EqualTo(20));
        }

        [Test]
        public void FindFirstIndex_ReturnsMinusOne_WhenMissing()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Home),
                new EncounterChainEntry("Boss", RoomType.Boss),
            });

            var chain = new EncounterChain(definition);
            Assert.That(chain.FindFirstIndex(RoomType.Elite), Is.EqualTo(-1));
        }

        [Test]
        public void Constructor_Throws_WhenFewerThanTwoEntries()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Home),
            });

            Assert.Throws<System.ArgumentException>(() => _ = new EncounterChain(definition));
        }
    }
}
