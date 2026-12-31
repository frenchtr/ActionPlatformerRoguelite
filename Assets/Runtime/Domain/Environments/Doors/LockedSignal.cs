namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors
{
    public readonly struct LockedSignal
    {
        public ILockable Lockable { get; init; }
    }
}
