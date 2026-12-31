namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Cross-track property identity for contribution buffering.
    /// </summary>
    public enum AnimatedPropertyKind
    {
        TransformLocalPosition = 0,
        TransformLocalRotation = 1,
        TransformLocalScale = 2,

        CanvasGroupAlpha = 10,
        RectAnchoredPosition = 11,
        RectSizeDelta = 12,
        GraphicColor = 13,
        ImageFillAmount = 14,
        RendererColor = 15,
    }

    public static class AnimatedPropertyKindUtil
    {
        public static AnimatedPropertyKind FromTransformChannel(TransformChannel channel)
        {
            switch (channel)
            {
                case TransformChannel.Rotation:
                    return AnimatedPropertyKind.TransformLocalRotation;
                case TransformChannel.Scale:
                    return AnimatedPropertyKind.TransformLocalScale;
                default:
                    return AnimatedPropertyKind.TransformLocalPosition;
            }
        }
    }
}
