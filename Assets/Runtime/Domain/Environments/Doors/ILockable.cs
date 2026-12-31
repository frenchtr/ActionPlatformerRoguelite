namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors
{
    public interface ILockable
    {
        bool IsLocked { get; }
        
        void SetLocked(bool state);
    }
}
