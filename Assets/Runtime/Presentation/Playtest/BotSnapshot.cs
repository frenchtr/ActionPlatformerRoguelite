using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    public struct BotHazard
    {
        public Vector3 Center;
        public Vector3 Size;
        public bool ParryWindowOpen;
    }

    /// <summary>
    /// One tick of what the playtest bot can see. Lists are reused by the builder.
    /// </summary>
    public sealed class BotSnapshot
    {
        public Vector3 PlayerPosition;
        public Vector3 PlayerVelocity;
        public int FacingSign = 1;
        public bool Grounded;
        public bool FloorAheadMissing;
        public bool WallAhead;
        public bool HeadroomBlocked;
        public bool StepAhead;
        public float DropEast = -1f;
        public float DropWest = -1f;

        /// <summary>
        /// Distance to a lip across the east gap, at this height. Negative when the gap has no landing.
        /// </summary>
        public float LandingEast = -1f;

        /// <summary>
        /// Distance to a lip across the west gap, at this height. Negative when the gap has no landing.
        /// </summary>
        public float LandingWest = -1f;
        public bool AbilityReady;
        public bool DashReady;
        public bool HasEastTarget;
        public Vector3 EastTarget;
        public bool EastDoorLocked;
        public bool EastDoorClosed;
        public float EastDoorX;
        public bool HasRoom;
        public RoomType RoomType;
        public bool ShopInRange;
        public bool RestInRange;
        public float SecondsWithoutProgress;
        public readonly List<Vector3> EnemyPositions = new();
        public readonly List<BotHazard> Hazards = new();

        public void ClearFrame()
        {
            this.EnemyPositions.Clear();
            this.Hazards.Clear();
            this.HasEastTarget = false;
            this.EastDoorLocked = false;
            this.EastDoorClosed = false;
            this.EastDoorX = 0f;
            this.HasRoom = false;
            this.ShopInRange = false;
            this.RestInRange = false;
            this.FloorAheadMissing = false;
            this.WallAhead = false;
            this.HeadroomBlocked = false;
            this.StepAhead = false;
            this.DropEast = -1f;
            this.DropWest = -1f;
            this.LandingEast = -1f;
            this.LandingWest = -1f;
            this.AbilityReady = false;
            this.DashReady = false;
        }
    }
}
