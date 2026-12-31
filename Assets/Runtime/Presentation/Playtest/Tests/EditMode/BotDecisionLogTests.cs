using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class BotDecisionLogTests
    {
        [Test]
        public void IdenticalRoute_IsWrittenOnce()
        {
            var sink = new ListSink();
            var log = new BotDecisionLog(sink);
            var snapshot = RouteSnapshot();
            var decision = NavigateEast();

            log.RecordRoute(12.4f, 4.1f, decision, snapshot);
            log.RecordRoute(12.5f, 4.2f, decision, snapshot);

            Assert.That(sink.Lines, Has.Count.EqualTo(1));
            Assert.That(sink.Lines[0], Does.StartWith("[Playtest] game=12.40 session=4.10 Navigate | "));
            Assert.That(sink.Lines[0], Does.Contain("walk east toward the exit"));
            Assert.That(
                sink.Lines[0],
                Does.Contain("room=Horde pos=(18.2, 1.0) grounded stuck=0.20 enemies=1 hazards=1 door=open"));
        }

        [Test]
        public void ChangedReason_IsWritten()
        {
            var sink = new ListSink();
            var log = new BotDecisionLog(sink);
            var snapshot = RouteSnapshot();
            var closing = new BotDecision(
                BotDecisionKind.Fight,
                "closing on an enemy",
                new CharacterCommand { MoveX = 1f });
            var attacking = new BotDecision(
                BotDecisionKind.Fight,
                "enemy in attack range and ability ready",
                new CharacterCommand { MoveX = 1f, AttackDown = true, AbilityDown = true });

            log.RecordRoute(1f, 1f, closing, snapshot);
            log.RecordRoute(1.1f, 1.1f, attacking, snapshot);

            Assert.That(sink.Lines, Has.Count.EqualTo(2));
            Assert.That(sink.Lines[1], Does.Contain("Fight | enemy in attack range and ability ready"));
        }

        [Test]
        public void ChangedMoveSign_IsWritten()
        {
            var sink = new ListSink();
            var log = new BotDecisionLog(sink);
            var snapshot = RouteSnapshot();
            var east = NavigateEast();
            var west = new BotDecision(
                BotDecisionKind.Navigate,
                "walk east toward the exit",
                new CharacterCommand { MoveX = -1f });

            log.RecordRoute(1f, 1f, east, snapshot);
            log.RecordRoute(1.1f, 1.1f, west, snapshot);

            Assert.That(sink.Lines, Has.Count.EqualTo(2));
        }

        [Test]
        public void SessionLines_AlwaysWriteAndBreakTheRouteStreak()
        {
            var sink = new ListSink();
            var log = new BotDecisionLog(sink);
            var snapshot = RouteSnapshot();
            var decision = NavigateEast();

            log.Record(1f, 1f, "Offering", "pick choice 0 of 3", "room=none");
            log.Record(1.1f, 1.1f, "Offering", "pick choice 0 of 3", "room=none");
            log.RecordRoute(2f, 2f, decision, snapshot);
            log.Record(2.1f, 2.1f, "Pause", "time scale is 0", BotDecisionLog.Context(snapshot));
            log.RecordRoute(3f, 3f, decision, snapshot);

            Assert.That(sink.Lines, Has.Count.EqualTo(5));
            Assert.That(sink.Lines[0], Does.Contain("Offering | pick choice 0 of 3"));
            Assert.That(sink.Lines[1], Does.Contain("Offering | pick choice 0 of 3"));
            Assert.That(sink.Lines[3], Does.Contain("Pause | time scale is 0"));
            Assert.That(sink.Lines[4], Does.Contain("Navigate | walk east toward the exit"));
        }

        private static BotDecision NavigateEast()
        {
            return new BotDecision(
                BotDecisionKind.Navigate,
                "walk east toward the exit",
                new CharacterCommand { MoveX = 1f });
        }

        private static BotSnapshot RouteSnapshot()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = new Vector3(18.2f, 1f, 0f),
                Grounded = true,
                HasRoom = true,
                RoomType = RoomType.Horde,
                SecondsWithoutProgress = 0.2f,
            };
            snapshot.EnemyPositions.Add(Vector3.zero);
            snapshot.Hazards.Add(default);
            return snapshot;
        }

        private sealed class ListSink : IBotDecisionSink
        {
            public readonly List<string> Lines = new();

            public void Write(string line)
            {
                this.Lines.Add(line);
            }
        }
    }
}
