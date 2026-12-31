namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public interface ILockable
    {
        bool IsLocked { get; }
        
        void SetLocked(bool state);
    }
}
