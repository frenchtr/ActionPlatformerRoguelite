using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingWaves
{
    public sealed class RemainingWavesPresenter : IDisposable
    {
        private readonly IRemainingWavesView view;
        private readonly ISignalBus signalBus;
        private string roomId;
        private RoomType roomType;
        private bool hasRoom;
        private bool shown;
        private readonly Dictionary<string, WaveProgressSignal> progressByRoom = new();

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
            this.progressByRoom[signal.RoomId ?? string.Empty] = signal;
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
            return this.roomId != null
                && this.progressByRoom.TryGetValue(this.roomId, out var signal)
                && this.TryPresent(signal);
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
