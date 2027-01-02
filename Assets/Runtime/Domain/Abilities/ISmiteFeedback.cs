using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Presentation hooks for Smite charge, stack lock, dump, and interrupt.</summary>
    public interface ISmiteFeedback
    {
        void SetCharging(bool charging, int stacks, float reservedMana, bool refunded, bool interrupted);

        void PlayStackLock(int stacks);

        void PlayDumpAudio(int stacks);

        void PlayDumpHit(Vector3 worldPosition, int stacks);
    }
}
