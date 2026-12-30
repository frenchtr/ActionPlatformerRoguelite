using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    public enum RoomType
    {
        Horde = 0,
        Elite = 1,
        Shop = 2,
        Boss = 3,
        Event = 4,
        /// <summary>Mid-run rest beat — heal interactable, not a combat clear.</summary>
        Rest = 5,
        /// <summary>Meta shell (product name Home) where the run begins — scene asset remains Hub.</summary>
        Home = 6,
        /// <summary>Traversal gate module (coupler throat) without its own encounter taxonomy.</summary>
        Gate = 7,
        /// <summary>Path-commitment landmark: pick next room type, then exit through the normal passage.</summary>
        Crossroads = 8,
    }
}
