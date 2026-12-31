using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// Grants a flat gold amount when a clear opts in with
    /// <see cref="RoomClearedSignal.GrantFlatGold"/> (event rooms).
    /// Combat clears leave that flag false; each enemy drops its own gold.
    /// Skips clears that set <see cref="RoomClearedSignal.SuppressGoldReward"/>.
    /// </summary>
    public sealed class RoomClearGoldGrant : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly IGoldWallet wallet;
        private readonly int amountPerClear;
        private readonly Func<float> getGoldMultiplier;
        private bool wasDisposed;

        public RoomClearGoldGrant(
            ISignalBus signalBus,
            IGoldWallet wallet,
            int amountPerClear,
            Func<float> getGoldMultiplier = null)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.amountPerClear = Math.Max(0, amountPerClear);
            this.getGoldMultiplier = getGoldMultiplier;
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

            if (!signal.GrantFlatGold || signal.SuppressGoldReward)
            {
                return;
            }

            var multiplier = Mathf.Max(0f, this.getGoldMultiplier?.Invoke() ?? 1f);
            if (multiplier <= 0f)
            {
                return;
            }

            var grant = Mathf.RoundToInt(this.amountPerClear * multiplier);
            if (this.amountPerClear > 0 && multiplier > 0f)
            {
                grant = Mathf.Max(1, grant);
            }

            this.wallet.Add(grant);
            Debug.Log(
                $"[RoomClearGoldGrant] +{grant} gold for room '{signal.RoomId}' (balance={this.wallet.Balance})");
        }
    }
}
