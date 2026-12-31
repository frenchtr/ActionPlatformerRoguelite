using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Where an attack is dangerous, and the volumes its telegraph draws.
    /// </summary>
    public interface IAttackHitShape
    {
        bool LayoutChanged { get; }

        int DamageZoneCount { get; }

        int IndicatorZoneCount { get; }

        void Begin();

        void TickTelegraph(bool canTrackPlayer);

        void CopyDamageZone(int index, out Vector3 center, out Vector3 size);

        void CopyIndicatorZone(int index, out Vector3 center, out Vector3 size);
    }
}
