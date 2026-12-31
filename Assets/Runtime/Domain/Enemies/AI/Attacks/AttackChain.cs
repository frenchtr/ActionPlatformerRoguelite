using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Index of a multi-swing verb. The shell decides whether to restart; this type does not read a phase profile.
    /// </summary>
    public sealed class AttackChain
    {
        public int Index { get; private set; }

        public int Count { get; private set; }

        public bool IsFirst => this.Index <= 0;

        public bool IsLast => this.Index >= this.Count - 1;

        public void Start(int count)
        {
            this.Count = Mathf.Max(1, count);
            this.Index = 0;
        }

        /// <summary>
        /// Moves to the next swing. True when another swing should begin in this same call.
        /// </summary>
        public bool TryAdvance()
        {
            this.Index++;
            return this.Index < this.Count;
        }

        public void Reset()
        {
            this.Index = 0;
            this.Count = 0;
        }
    }
}
