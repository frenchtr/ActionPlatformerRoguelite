using System.Globalization;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    public interface IBotDecisionSink
    {
        void Write(string line);
    }

    /// <summary>
    /// Formats playtest choices. Route lines are skipped while kind, reason, and move
    /// sign stay the same. Session lines always write, and they break that streak.
    /// </summary>
    public sealed class BotDecisionLog
    {
        private readonly IBotDecisionSink sink;
        private bool hasRoute;
        private BotDecisionKind lastKind;
        private string lastReason = string.Empty;
        private int lastMoveSign;

        public BotDecisionLog(IBotDecisionSink sink)
        {
            this.sink = sink;
        }

        public void RecordRoute(float gameTime, float sessionTime, BotDecision decision, BotSnapshot snapshot)
        {
            var moveSign = MoveSign(decision.Command.MoveX);
            if (this.hasRoute
                && decision.Kind == this.lastKind
                && decision.Reason == this.lastReason
                && moveSign == this.lastMoveSign)
            {
                return;
            }

            this.hasRoute = true;
            this.lastKind = decision.Kind;
            this.lastReason = decision.Reason ?? string.Empty;
            this.lastMoveSign = moveSign;
            this.Write(gameTime, sessionTime, decision.Kind.ToString(), this.lastReason, Context(snapshot));
        }

        public void Record(float gameTime, float sessionTime, string what, string why, string context)
        {
            this.hasRoute = false;
            this.Write(gameTime, sessionTime, what, why, context);
        }

        public static string Context(BotSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return "room=none pos=(0.0, 0.0) airborne stuck=0.00 enemies=0 hazards=0 door=open";
            }

            var room = snapshot.HasRoom ? snapshot.RoomType.ToString() : "none";
            var ground = snapshot.Grounded ? "grounded" : "airborne";
            var position = snapshot.PlayerPosition;
            return string.Format(
                CultureInfo.InvariantCulture,
                "room={0} pos=({1:0.0}, {2:0.0}) {3} stuck={4:0.00} enemies={5} hazards={6} door={7}",
                room,
                position.x,
                position.y,
                ground,
                snapshot.SecondsWithoutProgress,
                snapshot.EnemyPositions.Count,
                snapshot.Hazards.Count,
                DoorState(snapshot));
        }

        private void Write(float gameTime, float sessionTime, string what, string why, string context)
        {
            if (this.sink == null)
            {
                return;
            }

            this.sink.Write(string.Format(
                CultureInfo.InvariantCulture,
                "[Playtest] game={0:0.00} session={1:0.00} {2} | {3} | {4}",
                gameTime,
                sessionTime,
                what ?? string.Empty,
                why ?? string.Empty,
                context ?? string.Empty));
        }

        private static string DoorState(BotSnapshot snapshot)
        {
            if (snapshot.EastDoorLocked)
            {
                return "locked";
            }

            if (snapshot.EastDoorClosed)
            {
                return "closed";
            }

            return "open";
        }

        private static int MoveSign(float moveX)
        {
            if (moveX > 0f)
            {
                return 1;
            }

            if (moveX < 0f)
            {
                return -1;
            }

            return 0;
        }
    }
}
