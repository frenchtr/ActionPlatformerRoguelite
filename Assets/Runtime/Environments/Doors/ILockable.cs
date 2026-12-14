namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Environments
{
    public interface ILockable
    {
        bool IsLocked { get; }
        
        void SetLocked(bool state);
    }
}
