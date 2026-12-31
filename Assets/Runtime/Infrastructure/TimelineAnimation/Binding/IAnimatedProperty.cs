namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    /// <summary>
    /// Reads and writes an animatable value without coupling evaluation to a component type.
    /// </summary>
    public interface IAnimatedProperty<T>
    {
        T Read();

        void Write(T value);
    }
}
