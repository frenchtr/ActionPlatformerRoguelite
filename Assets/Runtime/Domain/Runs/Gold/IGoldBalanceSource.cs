using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// Read-only gold balance that reports changes. HUD binds this; spend and grants stay on <see cref="IGoldWallet"/>.
    /// </summary>
    public interface IGoldBalanceSource
    {
        int Balance { get; }

        event Action BalanceChanged;
    }
}
