using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Runtime façade for the active player character. Bound through <see cref="IPlayerService"/>.
    /// </summary>
    public interface IPlayer
    {
        Transform Root { get; }

        HealthBehaviour Health { get; }

        RunHostBehaviour RunHost { get; }

        GoldWalletBehaviour GoldWallet { get; }
    }
}
