using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Players module interface. Body, movement, input, and defeat.
    /// Health, Gold, and RunHost stay off the player body.
    /// </summary>
    public interface IPlayer
    {
        Transform Root { get; }

        bool IsDefeated { get; }
    }
}
