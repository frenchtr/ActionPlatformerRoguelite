namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Interpolation
{
    public interface IInterpolator<T> where T : struct
    {
        T Lerp(T from, T to, float t);
    }
}
