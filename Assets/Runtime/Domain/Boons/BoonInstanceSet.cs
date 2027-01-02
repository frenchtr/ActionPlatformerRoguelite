using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public sealed class BoonInstanceSet : IBoonInstances
    {
        private readonly List<BoonInstance> owned = new();

        public IReadOnlyList<BoonInstance> Owned => this.owned;

        public BoonInstance Find(IBoonTemplate template)
        {
            if (template == null)
            {
                return null;
            }

            for (var i = 0; i < this.owned.Count; i++)
            {
                if (ReferenceEquals(this.owned[i].Template, template))
                {
                    return this.owned[i];
                }
            }

            return null;
        }

        public int Rank(IBoonTemplate template)
        {
            var instance = this.Find(template);
            return instance != null ? instance.Rank : 0;
        }

        public BoonInstance Grant(IBoonTemplate template)
        {
            if (template == null)
            {
                return null;
            }

            var instance = this.Find(template);
            if (instance == null)
            {
                instance = new BoonInstance(template);
                this.owned.Add(instance);
            }

            instance.TryRaiseRank();
            return instance;
        }

        public void Clear()
        {
            this.owned.Clear();
        }
    }
}
