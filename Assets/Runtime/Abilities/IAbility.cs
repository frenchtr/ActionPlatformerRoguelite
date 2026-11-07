namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public interface IAbility
    {
        string Id { get; }
        float Cooldown { get; }

        AbilityCastResult TryCast(in AbilityCastContext context);
    }
}
