using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public sealed class TakenHealSet : ITakenHeals
    {
        private readonly List<HealOffering> taken = new();

        public bool Contains(HealOffering heal)
        {
            if (heal == null)
            {
                return false;
            }

            for (var i = 0; i < this.taken.Count; i++)
            {
                if (ReferenceEquals(this.taken[i], heal))
                {
                    return true;
                }
            }

            return false;
        }

        public void Mark(HealOffering heal)
        {
            if (heal == null || this.Contains(heal))
            {
                return;
            }

            this.taken.Add(heal);
        }

        public void Clear()
        {
            this.taken.Clear();
        }

        public void CopyTo(List<HealOffering> destination)
        {
            if (destination == null)
            {
                return;
            }

            for (var i = 0; i < this.taken.Count; i++)
            {
                destination.Add(this.taken[i]);
            }
        }
    }
}
