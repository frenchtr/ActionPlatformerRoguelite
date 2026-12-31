using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Waves already cleared out of a finite fight's total.
    /// <see cref="Show"/> is false before the fight starts and while it is endless.
    /// A cleared fight stays reported at a full bar. The HUD holds that bar, then fades it out.
    /// </summary>
    public readonly struct WaveProgress : IEquatable<WaveProgress>
    {
        public WaveProgress(int remaining, int total, int clearedCount, bool endless, bool show)
        {
            this.Remaining = remaining;
            this.Total = total;
            this.ClearedCount = clearedCount;
            this.Endless = endless;
            this.Show = show;
        }

        public int Remaining { get; }

        public int Total { get; }

        public int ClearedCount { get; }

        public bool Endless { get; }

        public bool Show { get; }

        public float Fill => this.Total <= 0 ? 0f : (float)this.ClearedCount / this.Total;

        public static WaveProgress Hidden(int total)
        {
            return new WaveProgress(0, total, total, false, false);
        }

        public bool Equals(WaveProgress other)
        {
            return this.Remaining == other.Remaining
                && this.Total == other.Total
                && this.ClearedCount == other.ClearedCount
                && this.Endless == other.Endless
                && this.Show == other.Show;
        }

        public override bool Equals(object obj)
        {
            return obj is WaveProgress other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = this.Remaining;
                hash = (hash * 397) ^ this.Total;
                hash = (hash * 397) ^ this.ClearedCount;
                hash = (hash * 397) ^ (this.Endless ? 1 : 0);
                hash = (hash * 397) ^ (this.Show ? 1 : 0);
                return hash;
            }
        }
    }
}
