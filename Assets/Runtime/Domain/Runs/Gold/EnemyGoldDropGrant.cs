using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// What a dying body is worth.
    /// </summary>
    public readonly struct EnemyGoldReading
    {
        public bool Found { get; init; }

        public int Amount { get; init; }
    }

    /// <summary>
    /// Credits the wallet once when an enemy with a gold value dies.
    /// </summary>
    public sealed class EnemyGoldDropGrant : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly IGoldWallet wallet;
        private readonly Func<IHasHealth, EnemyGoldReading> read;
        private readonly Func<float> getGoldMultiplier;
        private readonly HashSet<IHasHealth> paid = new();
        private bool wasDisposed;

        public EnemyGoldDropGrant(
            ISignalBus signalBus,
            IGoldWallet wallet,
            Func<IHasHealth, EnemyGoldReading> read,
            Func<float> getGoldMultiplier = null)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.read = read ?? throw new ArgumentNullException(nameof(read));
            this.getGoldMultiplier = getGoldMultiplier;
            this.signalBus.Subscribe<DiedSignal>(this.OnDied);
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<DiedSignal>(this.OnDied);
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.wasDisposed || signal.Target == null)
            {
                return;
            }

            var reading = this.read(signal.Target);
            if (!reading.Found || reading.Amount <= 0)
            {
                return;
            }

            var grant = Scale(reading.Amount, this.getGoldMultiplier?.Invoke() ?? 1f);
            if (grant <= 0 || !this.paid.Add(signal.Target))
            {
                return;
            }

            this.wallet.Add(grant);
        }

        /// <summary>
        /// Gold paid for a kill. Zero when the base or the multiplier is not positive.
        /// Otherwise rounds, and pays at least 1.
        /// </summary>
        public static int Scale(int amount, float multiplier)
        {
            if (amount <= 0)
            {
                return 0;
            }

            multiplier = Mathf.Max(0f, multiplier);
            if (multiplier <= 0f)
            {
                return 0;
            }

            return Mathf.Max(1, Mathf.RoundToInt(amount * multiplier));
        }
    }
}
