using System;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Adapts a spatial <see cref="RoomModule"/> to <see cref="IRoomArmingView"/>.
    /// </summary>
    public sealed class RoomArmingView : IRoomArmingView
    {
        private readonly RoomModule room;
        private Action entered;

        public RoomArmingView(RoomModule room)
        {
            this.room = room;
        }

        public RoomModule Source => this.room;

        public bool InhabitantsUnlocked => this.room != null && this.room.InhabitantsUnlocked;

        public bool IsPlayerInside()
        {
            return this.room != null && this.room.IsPlayerInside();
        }

        public void UnlockInhabitants()
        {
            this.room?.UnlockInhabitants();
        }

        public void SubscribeEntered(Action handler)
        {
            if (handler == null || this.room == null)
            {
                return;
            }

            if (this.entered == null)
            {
                this.room.PlayerEntered += this.OnPlayerEntered;
            }

            this.entered += handler;
        }

        public void UnsubscribeEntered(Action handler)
        {
            if (handler == null || this.room == null)
            {
                return;
            }

            this.entered -= handler;
            if (this.entered == null)
            {
                this.room.PlayerEntered -= this.OnPlayerEntered;
            }
        }

        private void OnPlayerEntered(RoomModule _)
        {
            this.entered?.Invoke();
        }
    }
}
