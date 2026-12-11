using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Ref-counted lock for player action input (move, jump, dash, attack, abilities, interact).
    /// UI overlays and other systems push/pop named reasons without stomping each other.
    /// </summary>
    public interface IGameplayInputGate
    {
        bool IsLocked { get; }

        event Action<bool> LockChanged;

        void PushLock(string reason);

        void PopLock(string reason);

        /// <summary>
        /// Advances deferred unlock timers. No-op for gates that unlock immediately.
        /// </summary>
        void Tick();
    }
}
