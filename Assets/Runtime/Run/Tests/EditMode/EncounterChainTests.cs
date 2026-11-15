using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class EncounterChainTests
    {
        [Test]
        public void Apr20Cadence_IncludesTeachingHordeAfterFirstGate()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Hub),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("TeachingHorde", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Horde_01", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Horde_02", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Elite", RoomType.Elite),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Shop", RoomType.Shop),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Horde_03", RoomType.Horde),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Boss", RoomType.Boss),
                new EncounterChainEntry("Gate", RoomType.Gate),
                new EncounterChainEntry("Hub", RoomType.Hub),
            });

            var chain = new EncounterChain(definition);

            Assert.That(chain.Count, Is.EqualTo(17));
            Assert.That(chain.GetRoomType(0), Is.EqualTo(RoomType.Hub));
            Assert.That(chain.GetRoomType(1), Is.EqualTo(RoomType.Gate));
            Assert.That(chain.GetSceneName(2), Is.EqualTo("TeachingHorde"));
            Assert.That(chain.GetRoomType(2), Is.EqualTo(RoomType.Horde));
            Assert.That(chain.GetSceneName(4), Is.EqualTo("Horde_01"));
            Assert.That(chain.FindFirstIndex(RoomType.Boss), Is.EqualTo(14));
            Assert.That(chain.TrailingHubIndex, Is.EqualTo(16));
        }

        [Test]
        public void Constructor_Throws_WhenFewerThanTwoEntries()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry("Hub", RoomType.Hub),
            });

            Assert.Throws<System.ArgumentException>(() => _ = new EncounterChain(definition));
        }
    }
}
