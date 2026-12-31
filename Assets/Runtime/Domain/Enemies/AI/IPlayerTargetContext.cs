using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Injection interface used by encounter activators and directors to bind the active player transform.
    /// </summary>
    public interface IPlayerTargetContext
    {
        Transform PlayerTarget { get; }

        void SetPlayerTarget(Transform playerRoot);
    }
}
