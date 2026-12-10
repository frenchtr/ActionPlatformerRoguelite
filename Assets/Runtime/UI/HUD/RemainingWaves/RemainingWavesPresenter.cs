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
        private bool hasLatest;
        private WaveProgressSignal latest;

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
            if (!this.IsWaveRoom() || !this.TryPresentLatest())
            {
                this.view.Hide();
            }
        }

        private void OnWaveProgress(WaveProgressSignal signal)
        {
            this.hasLatest = true;
            this.latest = signal;
            if (!this.IsCurrentFight(signal.RoomId))
            {
                return;
            }

            if (!this.TryPresent(signal))
            {
                this.shown = false;
                this.view.Hide();
            }
        }

        private bool TryPresentLatest()
        {
            return this.hasLatest
                && this.latest.RoomId == this.roomId
                && this.TryPresent(this.latest);
        }

        private bool TryPresent(WaveProgressSignal signal)
        {
            if (!signal.Show || signal.Total <= 0)
            {
                return false;
            }

            var completed = signal.Completed;
            if (completed < 0)
            {
                completed = 0;
            }

            if (completed > signal.Total)
            {
                completed = signal.Total;
            }

            var fill = (float)completed / signal.Total;
            var immediate = !this.shown;
            this.shown = true;
            this.view.Show(completed, signal.Total, fill, immediate);
            if (completed >= signal.Total)
            {
                this.view.Dismiss();
            }

            return true;
        }

        private bool IsWaveRoom()
        {
            return this.roomType == RoomType.Horde || this.roomType == RoomType.Elite;
        }

        private bool IsCurrentFight(string id)
        {
            return this.hasRoom && this.IsWaveRoom() && this.roomId == id;
        }
    }
}
