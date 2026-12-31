using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public interface IMana
    {
        IStat Current { get; }
        IStat Maximum { get; }

        /// <summary>
        /// When true, <see cref="Spend"/> leaves current mana unchanged.
        /// God mode writes this so abilities can be cast without draining mana.
        /// </summary>
        bool IsFrozen { get; set; }

        void Spend(IManaSpendSource source, float amount);
        void Restore(IManaRestoreSource source, float amount);
        void NotifySpendRejected(IManaSpendSource source);
        void Reset();

        float GetPercentage()
        {
            return this.Maximum.Value > 0f ? this.Current.Value / this.Maximum.Value : 0f;
        }
    }
}
