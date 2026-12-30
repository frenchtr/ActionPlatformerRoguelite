namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public sealed class ConditionBankChangedSignal
    {
        public IConditionBank Bank { get; init; }
    }
}
