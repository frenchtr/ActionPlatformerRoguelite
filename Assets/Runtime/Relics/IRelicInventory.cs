using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
{
    public interface IRelicInventory
    {
        IReadOnlyList<IRelic> Relics { get; }

        bool Owns(IRelic relic);
        bool TryAdd(IRelic relic);

        void Clear();
    }
}
