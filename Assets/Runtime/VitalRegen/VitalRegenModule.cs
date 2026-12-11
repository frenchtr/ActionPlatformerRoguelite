using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen
{
    public sealed class VitalRegenModule : CharacterModule, IVitalRegen, IHealingSource, IManaRestoreSource
    {
        private HealthBehaviour healthBehaviour;
        private ManaBehaviour manaBehaviour;

        private bool baselineCaptured;
        private float baselineHealthPerSecond;
        private float baselineManaPerSecond;

        private float healthPerSecond;
        private float manaPerSecond;

        public override int Priority => 5;

        public float HealthPerSecond => this.healthPerSecond;

        public float ManaPerSecond => this.manaPerSecond;

        private void Awake()
        {
            this.healthBehaviour = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.manaBehaviour = this.GetComponent<ManaBehaviour>()
                ?? this.GetComponentInChildren<ManaBehaviour>(true);
            this.CaptureBaseline();
        }

        public void AddHealthRegen(float amount)
        {
            this.healthPerSecond += amount;
        }

        public void AddManaRegen(float amount)
        {
            this.manaPerSecond += amount;
        }

        public void CaptureBaseline()
        {
            if (this.baselineCaptured)
            {
                return;
            }

            this.baselineCaptured = true;
            this.baselineHealthPerSecond = this.healthPerSecond;
            this.baselineManaPerSecond = this.manaPerSecond;
        }

        public void ResetTuning()
        {
            this.CaptureBaseline();
            this.healthPerSecond = this.baselineHealthPerSecond;
            this.manaPerSecond = this.baselineManaPerSecond;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            var health = this.healthBehaviour?.Health;
            if (health is global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health concrete
                && concrete.IsDead)
            {
                return;
            }

            var deltaTime = context.DeltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            if (this.healthPerSecond != 0f && health != null)
            {
                health.Heal(this, this.healthPerSecond * deltaTime);
            }

            var mana = this.manaBehaviour?.Mana;
            if (this.manaPerSecond != 0f && mana != null)
            {
                mana.Restore(this, this.manaPerSecond * deltaTime);
            }
        }
    }
}