using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public sealed class TakenBoonBehaviour : MonoBehaviour, ITakenBoons, ITakenHeals
    {
        private readonly TakenBoonSet takenBoons = new();
        private readonly List<HealOffering> takenHeals = new();

        public bool Contains(IBoon boon)
        {
            return this.takenBoons.Contains(boon);
        }

        public void Mark(IBoon boon)
        {
            this.takenBoons.Mark(boon);
        }

        public bool Contains(HealOffering heal)
        {
            if (heal == null)
            {
                return false;
            }

            for (var i = 0; i < this.takenHeals.Count; i++)
            {
                if (ReferenceEquals(this.takenHeals[i], heal))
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

            this.takenHeals.Add(heal);
        }

        public void Clear()
        {
            this.takenBoons.Clear();
            this.takenHeals.Clear();
        }

        public void CopyTo(List<HealOffering> destination)
        {
            if (destination == null)
            {
                return;
            }

            for (var i = 0; i < this.takenHeals.Count; i++)
            {
                destination.Add(this.takenHeals[i]);
            }
        }
    }
}
