using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics
{
    public class RelicInventoryBehaviour : MonoBehaviour, IRelicInventory
    {
        private readonly RelicInventory inventory = new();

        public IReadOnlyList<IRelic> Relics => this.inventory.Relics;

        public bool Owns(IRelic relic)
        {
            return this.inventory.Owns(relic);
        }

        public bool TryAdd(IRelic relic)
        {
            return this.inventory.TryAdd(relic);
        }

        public void Clear()
        {
            this.inventory.Clear();
        }
    }
}
