using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Event
{
    /// <summary>
    /// Placeholder event "The Lantern Keeper". Option copy never names the reward.
    /// Index 0 is a weapon upgrade, 1 is sustain, 2 is an ability upgrade.
    /// </summary>
    public static class LanternKeeperChoices
    {
        public const string Line =
            "Careful, traveler. The dark here is hungry, and I have only the one light left to burn. Tell me what you carry, and I'll trade you something for it.";

        public const string Grudge = "I carry a grudge.";

        public const string Wound = "I carry a wound.";

        public const string Nothing = "I carry nothing at all.";

        public const string GrudgeReply = "A sharp thing to carry. Let it sharpen what you swing.";

        public const string WoundReply = "Then let the lantern lick it clean.";

        public const string NothingReply =
            "Ah. Then you have room for something borrowed. Do not ask who it belongs to.";

        public static bool TryGetKind(int optionIndex, out OfferingKind kind)
        {
            switch (optionIndex)
            {
                case 0:
                    kind = OfferingKind.WeaponUpgrade;
                    return true;
                case 1:
                    kind = OfferingKind.Sustain;
                    return true;
                case 2:
                    kind = OfferingKind.AbilityUpgrade;
                    return true;
                default:
                    kind = default;
                    return false;
            }
        }

        public static string ReplyFor(int optionIndex)
        {
            switch (optionIndex)
            {
                case 0:
                    return GrudgeReply;
                case 1:
                    return WoundReply;
                case 2:
                    return NothingReply;
                default:
                    return string.Empty;
            }
        }
    }
}
