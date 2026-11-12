namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    public enum RoomType
    {
        Horde = 0,
        Elite = 1,
        Shop = 2,
        Boss = 3,
        Event = 4,
        /// <summary>Quiet downtime antechamber before combat — no encounter action.</summary>
        Gap = 5,
        /// <summary>Meta shell where the run begins — not part of the encounter chain payload.</summary>
        Hub = 6,
        /// <summary>Traversal gate module (coupler throat) without its own encounter taxonomy.</summary>
        Gate = 7,
    }
}
