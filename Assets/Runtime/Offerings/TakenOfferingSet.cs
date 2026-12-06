using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public sealed class TakenOfferingSet : ITakenOfferings
    {
        private readonly List<IOffering> taken = new();

        public bool Contains(IOffering offering)
        {
            if (offering == null)
            {
                return false;
            }

            for (var i = 0; i < this.taken.Count; i++)
            {
                if (ReferenceEquals(this.taken[i], offering))
                {
                    return true;
                }
            }

            return false;
        }

        public void Mark(IOffering offering)
        {
            if (offering == null || this.Contains(offering))
            {
                return;
            }

            this.taken.Add(offering);
        }

        public void Clear()
        {
            this.taken.Clear();
        }
    }
}
