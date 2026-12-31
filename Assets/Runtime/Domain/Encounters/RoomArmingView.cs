using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Adapts a spatial <see cref="IRoomIdentity"/> to <see cref="IRoomArmingView"/>.
    /// </summary>
    public sealed class RoomArmingView : IRoomArmingView
    {
        private readonly IRoomIdentity room;
        private Action entered;

        public RoomArmingView(IRoomIdentity room)
        {
            this.room = room;
        }

        public IRoomIdentity Source => this.room;

        public bool InhabitantsUnlocked => this.room != null && this.room.InhabitantsUnlocked;

        public bool IsPlayerInside()
        {
            return this.room != null && this.room.IsPlayerInside();
        }

        public void UnlockInhabitants()
        {
            RoomPassages.AsRoom(this.room)?.UnlockInhabitants();
        }

        public void SubscribeEntered(Action handler)
        {
            var shell = RoomPassages.AsRoom(this.room);
            if (handler == null || shell == null)
            {
                return;
            }

            if (this.entered == null)
            {
                shell.PlayerEntered += this.OnPlayerEntered;
            }

            this.entered += handler;
        }

        public void UnsubscribeEntered(Action handler)
        {
            var shell = RoomPassages.AsRoom(this.room);
            if (handler == null || shell == null)
            {
                return;
            }

            this.entered -= handler;
            if (this.entered == null)
            {
                shell.PlayerEntered -= this.OnPlayerEntered;
            }
        }

        private void OnPlayerEntered(RoomModule _)
        {
            this.entered?.Invoke();
        }
    }
}
