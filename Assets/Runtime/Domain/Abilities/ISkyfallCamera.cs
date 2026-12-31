using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Camera follow and kick that a Skyfall cast drives. Presentation supplies the engine implementation.
    /// </summary>
    public interface ISkyfallCamera
    {
        void Follow(Transform target);

        void Restore();

        void Kick(float force);
    }
}
