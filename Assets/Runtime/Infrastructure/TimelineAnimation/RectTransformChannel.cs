namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    public enum RectTransformChannel
    {
        AnchoredPosition = 0,
        SizeDelta = 1,
    }

    public static class RectTransformChannelUtil
    {
        public static AnimatedPropertyKind ToPropertyKind(RectTransformChannel channel)
        {
            return channel == RectTransformChannel.SizeDelta
                ? AnimatedPropertyKind.RectSizeDelta
                : AnimatedPropertyKind.RectAnchoredPosition;
        }
    }
}
