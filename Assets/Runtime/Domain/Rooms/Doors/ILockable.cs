namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    public interface ILockable
    {
        bool IsLocked { get; }
        void Lock(bool animate = true);
        void Unlock();
    }
}
