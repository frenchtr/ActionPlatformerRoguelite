using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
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

        [SerializeField]
        private ShopStockLedger shopStockLedger;

        public bool IsActive => this.isActive;

        public string WeaponId => this.weaponId;

        public string AbilityId => this.abilityId;

        public void BeginRun(StarterKitDefinition kit)
        {
            this.Clear();

            if (kit != null)
            {
                this.weaponId = kit.WeaponId ?? string.Empty;
                this.abilityId = kit.AbilityId ?? string.Empty;
            }

            this.isActive = true;
            Debug.Log(
                $"[RunSession] BeginRun wipe+kit weapon={this.weaponId} ability={this.abilityId}");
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
            // In-run gold is owned by RunMetaBootstrap (reset on ApplyForNewRun).
            this.shopStockLedger?.Clear();
        }
    }
}
