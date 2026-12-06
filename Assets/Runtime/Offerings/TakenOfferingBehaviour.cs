using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public sealed class TakenOfferingBehaviour : MonoBehaviour, ITakenOfferings
    {
        private readonly TakenOfferingSet taken = new();

        public bool Contains(IOffering offering)
        {
            return this.taken.Contains(offering);
        }

        public void Mark(IOffering offering)
        {
            this.taken.Mark(offering);
        }

        public void Clear()
        {
            this.taken.Clear();
        }
    }
}
