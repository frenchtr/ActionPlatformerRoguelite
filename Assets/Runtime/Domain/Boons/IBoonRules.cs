namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public interface IBoonRules
    {
        bool Has(BoonRuleId rule);

        bool IsLocked(VerbLock verb);

        void Grant(BoonRuleId rule, float primary, float secondary);

        void Clear();
    }
}
