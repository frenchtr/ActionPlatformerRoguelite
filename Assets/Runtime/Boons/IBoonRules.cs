namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public interface IBoonRules
    {
        bool Has(BoonRuleId rule);

        bool IsLocked(VerbLock verb);

        void Grant(BoonRuleId rule, float primary, float secondary);

        void AddMagnitude(string key, float amount);

        float Magnitude(string key);

        void Clear();
    }
}
