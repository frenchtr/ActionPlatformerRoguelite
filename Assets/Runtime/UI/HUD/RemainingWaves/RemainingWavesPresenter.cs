using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves
{
    public sealed class RemainingWavesPresenter : IDisposable
    {
        private readonly IRemainingWavesView view;
        private readonly ISignalBus signalBus;
        private string roomId;
        private RoomType roomType;
        private bool hasRoom;
        private bool shown;

        public RemainingWavesPresenter(IRemainingWavesView view, ISignalBus signalBus)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            if (this.signalBus != null)
            {
                this.signalBus.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
                this.signalBus.Subscribe<WaveProgressSignal>(this.OnWaveProgress);
            }

            this.view.Hide();
        }

        public void Dispose()
        {
            if (this.signalBus == null)
            {
                return;
            }

            this.signalBus.Unsubscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.signalBus.Unsubscribe<WaveProgressSignal>(this.OnWaveProgress);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            var room = signal.Room;
            this.shown = false;
            if (room == null)
            {
                this.hasRoom = false;
                this.roomId = null;
                this.view.Hide();
                return;
            }

            this.hasRoom = true;
            this.roomId = room.RoomId;
            this.roomType = room.RoomType;
            this.view.Hide();
        }

        private void OnWaveProgress(WaveProgressSignal signal)
        {
            if (!this.IsCurrentFight(signal.RoomId))
            {
                return;
            }

            if (!signal.Show || signal.Total <= 0)
            {
                this.shown = false;
                this.view.Hide();
                return;
            }

            var cleared = signal.Total - signal.Remaining;
            if (cleared < 0)
            {
                cleared = 0;
            }

            var fill = (float)cleared / signal.Total;
            var immediate = !this.shown;
            this.shown = true;
            this.view.Show(signal.Remaining, signal.Total, fill, immediate);
        }

        private bool IsCurrentFight(string id)
        {
            return this.hasRoom
                && (this.roomType == RoomType.Horde || this.roomType == RoomType.Elite)
                && this.roomId == id;
        }
    }
}
