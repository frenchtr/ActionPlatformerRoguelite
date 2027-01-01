using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public sealed class TakenBoonBehaviour : MonoBehaviour, ITakenBoons, ITakenHeals, IBoonStacks, IBoonInstances, IOfferingPity
    {
        private readonly TakenBoonSet takenBoons = new();
        private readonly List<HealOffering> takenHeals = new();
        private readonly Dictionary<IBoon, int> stacks = new();
        private readonly BoonInstanceSet instances = new();
        private readonly List<OwedSlot> owed = new();
        private string epicId;
        private int epicPasses;
        private bool epicForced;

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

        public int Count(IBoon boon)
        {
            if (boon == null)
            {
                return 0;
            }

            return this.stacks.TryGetValue(boon, out var count) ? count : 0;
        }

        public void Note(IBoon boon)
        {
            if (boon == null)
            {
                return;
            }

            this.stacks.TryGetValue(boon, out var count);
            this.stacks[boon] = count + 1;
        }

        public IReadOnlyList<BoonInstance> Owned => this.instances.Owned;

        public BoonInstance Find(IBoonTemplate template)
        {
            return this.instances.Find(template);
        }

        public int Rank(IBoonTemplate template)
        {
            return this.instances.Rank(template);
        }

        public BoonInstance Grant(IBoonTemplate template)
        {
            return this.instances.Grant(template);
        }

        public void Clear()
        {
            this.takenBoons.Clear();
            this.takenHeals.Clear();
            this.stacks.Clear();
            this.instances.Clear();
            this.owed.Clear();
            this.epicId = null;
            this.epicPasses = 0;
            this.epicForced = false;
        }

        public bool HasOwed(OfferingEncounter encounter, OfferingSlot slot)
        {
            return this.FindOwed(encounter, slot) >= 0;
        }

        public void Owe(OfferingEncounter encounter, OfferingSlot slot)
        {
            if (this.FindOwed(encounter, slot) >= 0)
            {
                return;
            }

            this.owed.Add(new OwedSlot(encounter, slot));
        }

        public void ClearOwed(OfferingEncounter encounter, OfferingSlot slot)
        {
            var index = this.FindOwed(encounter, slot);
            if (index >= 0)
            {
                this.owed.RemoveAt(index);
            }
        }

        public void NoteEpic(string boonId, bool taken)
        {
            if (string.IsNullOrEmpty(boonId))
            {
                return;
            }

            if (taken)
            {
                if (this.epicId == boonId)
                {
                    this.epicId = null;
                    this.epicPasses = 0;
                    this.epicForced = false;
                }

                return;
            }

            if (this.epicId != boonId)
            {
                this.epicId = boonId;
                this.epicPasses = 1;
            }
            else
            {
                this.epicPasses++;
            }

            this.epicForced = this.epicPasses >= 2;
        }

        public bool TryForcedEpic(out string boonId)
        {
            boonId = this.epicForced ? this.epicId : null;
            return this.epicForced && !string.IsNullOrEmpty(this.epicId);
        }

        private int FindOwed(OfferingEncounter encounter, OfferingSlot slot)
        {
            for (var i = 0; i < this.owed.Count; i++)
            {
                if (this.owed[i].Encounter == encounter && this.owed[i].Slot == slot)
                {
                    return i;
                }
            }

            return -1;
        }

        private readonly struct OwedSlot
        {
            public OwedSlot(OfferingEncounter encounter, OfferingSlot slot)
            {
                this.Encounter = encounter;
                this.Slot = slot;
            }

            public OfferingEncounter Encounter { get; }

            public OfferingSlot Slot { get; }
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
