using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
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
                if (ReferenceEquals(this.relics[i], relic))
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
    }
}
