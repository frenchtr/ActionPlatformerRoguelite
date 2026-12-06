namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public static class UniqueOfferingRules
    {
        public static bool Allows(bool unique, IOffering offering, IOfferingHost host)
        {
            if (!unique || offering == null)
            {
                return true;
            }

            if (host == null || !host.TryGet<ITakenOfferings>(out var taken))
            {
                return true;
            }

            return !taken.Contains(offering);
        }

        public static void MarkTaken(bool unique, IOffering offering, IOfferingHost host)
        {
            if (!unique || offering == null || host == null)
            {
                return;
            }

            if (host.TryGet<ITakenOfferings>(out var taken))
            {
                taken.Mark(offering);
            }
        }
    }
}
