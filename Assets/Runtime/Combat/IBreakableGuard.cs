namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// An enemy defense that a committed melee swing can shatter open for a short window.
    /// </summary>
    public interface IBreakableGuard
    {
        bool IsGuarding { get; }

        void Break(float duration);
    }
}
