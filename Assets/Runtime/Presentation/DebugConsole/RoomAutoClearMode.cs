using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// While enabled, force-clears each sealed room as the player enters it.
    /// </summary>
    public sealed class RoomAutoClearMode
    {
        private readonly Action<string> clearRoom;
        private ISignalBus bus;
        private bool enabled;

        public RoomAutoClearMode(Action<string> clearRoom)
        {
            this.clearRoom = clearRoom ?? throw new ArgumentNullException(nameof(clearRoom));
        }

        public bool Enabled => this.enabled;

        public void Enable(ISignalBus signalBus)
        {
            if (signalBus == null)
            {
                throw new ArgumentNullException(nameof(signalBus));
            }

            if (this.enabled && ReferenceEquals(this.bus, signalBus))
            {
                return;
            }

            this.Disable();
            this.bus = signalBus;
            this.bus.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.enabled = true;
        }

        public void Disable()
        {
            if (this.enabled && this.bus != null)
            {
                this.bus.Unsubscribe<RoomEnteredSignal>(this.OnRoomEntered);
            }

            this.bus = null;
            this.enabled = false;
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            var room = signal.Room;
            if (room == null || string.IsNullOrEmpty(room.RoomId))
            {
                return;
            }

            if (!RoomExitClearPolicy.RequiresClear(room.RoomType))
            {
                return;
            }

            this.clearRoom(room.RoomId);
        }
    }
}
