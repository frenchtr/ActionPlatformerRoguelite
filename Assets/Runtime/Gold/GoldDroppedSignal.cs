using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// A kill just credited gold. The HUD shows the amount at <see cref="WorldPosition"/>.
    /// </summary>
    public readonly struct GoldDroppedSignal
    {
        public int Amount { get; init; }

        public Vector3 WorldPosition { get; init; }
    }
}
