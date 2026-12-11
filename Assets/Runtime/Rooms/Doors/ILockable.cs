namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public interface ILockable
    {
        bool IsLocked { get; }
        void Lock(bool animate = true);
        void Unlock();
    }
}
