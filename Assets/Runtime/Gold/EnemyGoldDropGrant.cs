using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// What a dying body is worth, and where the payout should appear.
    /// </summary>
    public readonly struct EnemyGoldReading
    {
        public bool Found { get; init; }

        public int Amount { get; init; }

        public Vector3 WorldPosition { get; init; }
    }

    /// <summary>
    /// World point for a gold popup: above the capsule crown, higher than a damage number.
    /// Damage numbers clear the crown by 0.25; this uses <see cref="ClearanceAboveCrown"/>.
    /// </summary>
    public static class EnemyGoldDropAnchor
    {
        public const float ClearanceAboveCrown = 0.7f;

        public static Vector3 WorldPosition(Component body)
        {
            if (body == null)
            {
                return Vector3.zero;
            }

            var capsule = body.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                var localTop = capsule.center + Vector3.up * (capsule.height * 0.5f + ClearanceAboveCrown);
                return body.transform.TransformPoint(localTop);
            }

            return body.transform.position + Vector3.up * (1.6f + ClearanceAboveCrown);
        }
    }

    /// <summary>
    /// Credits the wallet once when an enemy with a gold value dies, then publishes
    /// <see cref="GoldDroppedSignal"/> so the HUD can show the payout.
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

            var multiplier = Mathf.Max(0f, this.getGoldMultiplier?.Invoke() ?? 1f);
            if (multiplier <= 0f)
            {
                return;
            }

            if (!this.paid.Add(signal.Target))
            {
                return;
            }

            var grant = Mathf.Max(1, Mathf.RoundToInt(reading.Amount * multiplier));
            this.wallet.Add(grant);
            this.signalBus.Publish(new GoldDroppedSignal
            {
                Amount = grant,
                WorldPosition = reading.WorldPosition,
            });
        }
    }
}
