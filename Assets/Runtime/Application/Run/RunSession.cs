using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    [CreateAssetMenu(
        fileName = "Run Session",
        menuName = "Action Platformer/Run/Run Session")]
    public sealed class RunSession : ScriptableObject, IRunSession
    {
        [SerializeField]
        private bool isActive;

        [SerializeField]
        private string weaponId = string.Empty;

        [SerializeField]
        private string abilityId = string.Empty;

        public bool IsActive => this.isActive;

        public string WeaponId => this.weaponId;

        public string AbilityId => this.abilityId;

        public void BeginRun(StarterKitDefinition kit)
        {
            this.BeginRun(kit, null);
        }

        public void BeginRun(StarterKitDefinition kit, string weaponIdOverride)
        {
            this.Clear();

            if (kit != null)
            {
                var weaponId = string.IsNullOrEmpty(weaponIdOverride)
                    ? kit.WeaponId
                    : weaponIdOverride;
                this.weaponId = weaponId ?? string.Empty;
                this.abilityId = kit.AbilityId ?? string.Empty;
            }

            this.isActive = true;
            Debug.Log(
                $"[RunSession] BeginRun wipe+kit weapon={this.weaponId} ability={this.abilityId}");
        }

        public void SetAbilityId(string abilityId)
        {
            this.abilityId = abilityId ?? string.Empty;
        }

        public void EndRun()
        {
            this.Clear();
            Debug.Log("[RunSession] EndRun — session inactive");
        }

        private void Clear()
        {
            this.isActive = false;
            this.weaponId = string.Empty;
            this.abilityId = string.Empty;
            // Shop stock is cleared by IRunEconomy (RunMetaBootstrap) on ApplyForNewRun.
        }
    }
}
