using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Grants a flat gold amount whenever a combat room clears.
    /// Skips clears that set <see cref="RoomClearedSignal.SuppressGoldReward"/>
    /// (shop / gap seams for APR-20).
    /// </summary>
    public sealed class RoomClearGoldGrant : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly IGoldWallet wallet;
        private readonly int amountPerClear;
        private bool wasDisposed;

        public RoomClearGoldGrant(ISignalBus signalBus, IGoldWallet wallet, int amountPerClear)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.amountPerClear = Math.Max(0, amountPerClear);
            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
        }

        public int AmountPerClear => this.amountPerClear;

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.wasDisposed || this.amountPerClear <= 0)
            {
                return;
            }

            if (signal.SuppressGoldReward)
            {
                return;
            }

            this.wallet.Add(this.amountPerClear);
            Debug.Log(
                $"[RoomClearGoldGrant] +{this.amountPerClear} gold for room '{signal.RoomId}' (balance={this.wallet.Balance})");
        }
    }
}
