namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Environments
{
    public readonly struct LockedSignal
    {
        public ILockable Lockable { get; init; }
    }
}
