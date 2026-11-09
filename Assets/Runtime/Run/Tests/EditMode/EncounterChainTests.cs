using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class EncounterChainTests
    {
        [Test]
        public void Apr20Cadence_AdvancesThroughExits_AndCompletesOnBossClear()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry(RoomType.Gap, "GapStub"),
                new EncounterChainEntry(RoomType.Horde, "HordeStub"),
                new EncounterChainEntry(RoomType.Horde, "HordeStub"),
                new EncounterChainEntry(RoomType.Elite, "EliteStub"),
                new EncounterChainEntry(RoomType.Shop, "ShopStub"),
                new EncounterChainEntry(RoomType.Horde, "HordeStub"),
                new EncounterChainEntry(RoomType.Boss, "BossStub"),
            });

            var chain = new EncounterChain(definition);

            Assert.That(chain.Count, Is.EqualTo(7));
            Assert.That(chain.GetEntry(3).RoomType, Is.EqualTo(RoomType.Elite));
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Gap));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Elite));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Shop));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(chain.TryAdvanceAfterExit(), Is.True);
            Assert.That(chain.CurrentRoomType, Is.EqualTo(RoomType.Boss));

            // Boss is last: advancing after exit marks the chain complete (Hub walk-out is not a chain entry).
            Assert.That(chain.TryAdvanceAfterExit(), Is.False);
            Assert.That(chain.IsComplete, Is.True);
            Assert.That(chain.TryAdvanceAfterExit(), Is.False);
        }

        [Test]
        public void CompleteFromBossClear_MarksComplete_WhileStillOnBoss()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry(RoomType.Boss, "BossStub"),
            });

            var chain = new EncounterChain(definition);
            chain.CompleteFromBossClear();
            Assert.That(chain.IsComplete, Is.True);
            Assert.That(chain.TryAdvanceAfterExit(), Is.False);
        }

        [Test]
        public void CompleteFromBossClear_Throws_WhenCurrentIsNotBoss()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            definition.SetEntries(new[]
            {
                new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            });

            var chain = new EncounterChain(definition);
            Assert.Throws<System.InvalidOperationException>(() => chain.CompleteFromBossClear());
        }
    }
}
