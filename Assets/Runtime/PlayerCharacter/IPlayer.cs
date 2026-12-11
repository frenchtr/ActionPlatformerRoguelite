using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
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
