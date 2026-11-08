namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    public enum RoomType
    {
        Horde = 0,
        Elite = 1,
        Shop = 2,
        Boss = 3,
        Event = 4,
        /// <summary>Empty connector so the next combat room stays off-camera until the player advances.</summary>
        Gap = 5,
    }
}
