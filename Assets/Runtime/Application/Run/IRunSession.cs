using TravisRFrench.ActionPlatformerRoguelite.Content.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    public interface IRunSession
    {
        bool IsActive { get; }

        string WeaponId { get; }

        string AbilityId { get; }

        void BeginRun(StarterKitDefinition kit);

        void SetAbilityId(string abilityId);

        void EndRun();
    }
}
