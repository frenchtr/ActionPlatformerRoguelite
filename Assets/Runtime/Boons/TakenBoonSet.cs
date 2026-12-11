using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public sealed class TakenBoonSet : ITakenBoons
    {
        private readonly List<IBoon> taken = new();

        public bool Contains(IBoon boon)
        {
            if (boon == null)
            {
                return false;
            }

            for (var i = 0; i < this.taken.Count; i++)
            {
                if (ReferenceEquals(this.taken[i], boon))
                {
                    return true;
                }
            }

            return false;
        }

        public void Mark(IBoon boon)
        {
            if (boon == null || this.Contains(boon))
            {
                return;
            }

            this.taken.Add(boon);
        }

        public void Clear()
        {
            this.taken.Clear();
        }
    }
}
