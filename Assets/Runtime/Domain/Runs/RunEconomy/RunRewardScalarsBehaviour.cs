using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy
{
    public sealed class RunRewardScalarsBehaviour : MonoBehaviour, IRunRewardScalars, IEffectSource
    {
        private Stat xpGain;
        private Stat goldGain;
        private Stat shopPrice;

        public IStat XpGain => this.xpGain;

        public IStat GoldGain => this.goldGain;

        public IStat ShopPrice => this.shopPrice;

        private void Awake()
        {
            this.xpGain = new Stat { Base = 1f };
            this.goldGain = new Stat { Base = 1f };
            this.shopPrice = new Stat { Base = 1f };
        }

        public void Reset()
        {
            this.xpGain?.ClearModifiers();
            this.goldGain?.ClearModifiers();
            this.shopPrice?.ClearModifiers();

            if (this.xpGain != null)
            {
                this.xpGain.Base = 1f;
            }

            if (this.goldGain != null)
            {
                this.goldGain.Base = 1f;
            }

            if (this.shopPrice != null)
            {
                this.shopPrice.Base = 1f;
            }
        }
    }
}