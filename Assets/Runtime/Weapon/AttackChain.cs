namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Three light swings. A press during recovery cuts the tail and starts the next clip (APR-241).
    /// The third swing does not buffer another link. Waiting out a recovery returns to the first clip.
    /// </summary>
    public sealed class AttackChain
    {
        public const int Length = 3;

        /// <summary>Recovery left after a link press. Long enough to keep a punish window (APR-264).</summary>
        public const float LinkGap = 0.22f;

        public int Step { get; private set; }

        public bool Buffered { get; private set; }

        public bool TryBuffer()
        {
            if (this.Step >= Length - 1)
            {
                return false;
            }

            this.Buffered = true;
            return true;
        }

        public bool Consume(out int step)
        {
            if (!this.Buffered)
            {
                step = this.Step;
                return false;
            }

            this.Buffered = false;
            this.Step++;
            step = this.Step;
            return true;
        }

        public void Reset()
        {
            this.Step = 0;
            this.Buffered = false;
        }
    }
}
