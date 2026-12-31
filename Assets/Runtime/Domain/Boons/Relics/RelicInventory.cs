using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics
{
    public sealed class RelicInventory : IRelicInventory
    {
        private readonly List<IRelic> relics = new();

        public IReadOnlyList<IRelic> Relics => this.relics;

        public bool Owns(IRelic relic)
        {
            if (relic == null)
            {
                return false;
            }

            for (var i = 0; i < this.relics.Count; i++)
            {
                var owned = this.relics[i];
                if (ReferenceEquals(owned, relic))
                {
                    return true;
                }

                if (owned != null
                    && !string.IsNullOrEmpty(owned.Id)
                    && owned.Id == relic.Id)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryAdd(IRelic relic)
        {
            if (relic == null || this.Owns(relic))
            {
                return false;
            }

            this.relics.Add(relic);
            return true;
        }

        public void Clear()
        {
            this.relics.Clear();
        }
    }
}
