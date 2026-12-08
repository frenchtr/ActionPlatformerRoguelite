using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Run-wide encounter wallet. Rooms spend it when an enemy appears, and a clear
    /// fills it back up to <see cref="Ceiling"/>. Spending never drives it below zero.
    /// </summary>
    public sealed class EncounterBudget
    {
        /// <summary>
        /// Enough for the largest authored room (wave ceilings 6 + 9 + 13) when it starts full.
        /// </summary>
        public const int DefaultCeiling = 28;

        public EncounterBudget(int ceiling, int current)
        {
            this.Ceiling = ceiling > 0 ? ceiling : 0;
            this.Current = this.Clamp(current);
        }

        public int Current { get; private set; }

        public int Ceiling { get; private set; }

        public event Action Changed;

        public static EncounterBudget CreateFull()
        {
            return new EncounterBudget(DefaultCeiling, DefaultCeiling);
        }

        public void Fill()
        {
            this.SetCurrent(this.Ceiling);
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            this.SetCurrent(this.Current + amount);
        }

        public void SetCurrent(int value)
        {
            var next = this.Clamp(value);
            if (next == this.Current)
            {
                return;
            }

            this.Current = next;
            this.Changed?.Invoke();
        }

        public void SetCeiling(int ceiling)
        {
            var next = ceiling > 0 ? ceiling : 0;
            if (next == this.Ceiling && this.Current <= next)
            {
                return;
            }

            this.Ceiling = next;
            this.Current = this.Clamp(this.Current);
            this.Changed?.Invoke();
        }

        /// <summary>
        /// Removes up to <paramref name="cost"/> and returns what was actually removed.
        /// </summary>
        public int Spend(int cost)
        {
            if (cost <= 0 || this.Current <= 0)
            {
                return 0;
            }

            var spent = cost < this.Current ? cost : this.Current;
            this.Current -= spent;
            this.Changed?.Invoke();
            return spent;
        }

        private int Clamp(int value)
        {
            if (value < 0)
            {
                return 0;
            }

            if (value > this.Ceiling)
            {
                return this.Ceiling;
            }

            return value;
        }
    }
}
