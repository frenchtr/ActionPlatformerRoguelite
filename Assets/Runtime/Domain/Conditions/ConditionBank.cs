using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Holds <see cref="ICondition"/> instances for an entity and ticks their lifetimes.
    /// A template that persists until removed is ticked, but only leaves through remove, dispel, or clear.
    /// </summary>
    public sealed class ConditionBank : MonoBehaviour, IConditionBank
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly List<ICondition> conditions = new();

        public IReadOnlyList<ICondition> Conditions => this.conditions;

        private ISignalBus Bus => this.signalBus;

        /// <summary>
        /// Assigns the signal bus when a bank is added at runtime and has none serialized.
        /// </summary>
        public void AssignSignalBus(ScriptableSignalBus bus)
        {
            if (this.signalBus == null)
            {
                this.signalBus = bus;
            }
        }

        public void Apply(IConditionTemplate template, GameObject source)
        {
            if (template == null)
            {
                return;
            }

            var templateId = template.Id;
            var currentCount = this.CountByTemplateId(templateId);

            if (currentCount < template.MaxStacks)
            {
                var condition = template.Create(source, this);
                if (condition == null)
                {
                    return;
                }

                this.conditions.Add(condition);
                this.NotifyApplied(condition, source);
            }

            if (template.StackRefreshMode == ConditionStackRefreshMode.RefreshAll)
            {
                this.RefreshAllDurations(templateId, template.Duration);
            }

            this.PublishChanged();
        }

        public bool Remove(ICondition condition)
        {
            if (condition == null)
            {
                return false;
            }

            var index = this.conditions.IndexOf(condition);
            if (index < 0)
            {
                return false;
            }

            this.RemoveAt(index, notify: true);
            return true;
        }

        public bool Dispel(ICondition condition)
        {
            if (condition == null || this.conditions.IndexOf(condition) < 0)
            {
                return false;
            }

            var source = condition is Condition concrete ? concrete.Source : this.gameObject;
            this.NotifyDispelled(condition, source);

            if (this.conditions.IndexOf(condition) < 0)
            {
                return true;
            }

            return this.Remove(condition);
        }

        public void Clear()
        {
            if (this.conditions.Count == 0)
            {
                return;
            }

            for (var i = this.conditions.Count - 1; i >= 0; i--)
            {
                this.RemoveAt(i, notify: false);
            }

            this.PublishChanged();
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || this.conditions.Count == 0)
            {
                return;
            }

            for (var i = this.conditions.Count - 1; i >= 0; i--)
            {
                var condition = this.conditions[i];
                var source = condition is Condition concrete ? concrete.Source : this.gameObject;
                if (PersistsUntilRemoved(condition))
                {
                    this.NotifyTicked(condition, source, deltaTime);
                    continue;
                }

                condition.RemainingDuration -= deltaTime;
                this.NotifyTicked(condition, source, deltaTime);
                if (condition.RemainingDuration > 0f)
                {
                    continue;
                }

                this.NotifyExpired(condition, source);
                this.RemoveAt(i, notify: true);
            }
        }

        public void ArmLatestTick(string templateId, float bonusPerSecond)
        {
            if (string.IsNullOrEmpty(templateId) || bonusPerSecond == 0f)
            {
                return;
            }

            for (var i = this.conditions.Count - 1; i >= 0; i--)
            {
                if (this.conditions[i] is Condition condition && condition.TemplateId == templateId)
                {
                    condition.AddTickBonus(bonusPerSecond);
                    return;
                }
            }
        }

        public int CountByTemplateId(string templateId)
        {
            if (string.IsNullOrEmpty(templateId))
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < this.conditions.Count; i++)
            {
                if (this.conditions[i].TemplateId == templateId)
                {
                    count++;
                }
            }

            return count;
        }

        private void Update()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }

        private void RefreshAllDurations(string templateId, float duration)
        {
            for (var i = 0; i < this.conditions.Count; i++)
            {
                var condition = this.conditions[i];
                if (condition.TemplateId == templateId)
                {
                    condition.RemainingDuration = duration;
                }
            }
        }

        private void RemoveAt(int index, bool notify)
        {
            var condition = this.conditions[index];
            this.conditions.RemoveAt(index);

            // Every exit calls OnRemoved: after OnExpired, after OnDispelled, or on its own for teardown.
            var source = condition is Condition concrete ? concrete.Source : this.gameObject;
            this.NotifyRemoved(condition, source);

            if (notify)
            {
                this.PublishChanged();
            }
        }

        private void PublishChanged()
        {
            this.Bus?.Publish(new ConditionBankChangedSignal { Bank = this });
        }

        private static bool PersistsUntilRemoved(ICondition condition)
        {
            if (condition is Condition concrete)
            {
                return concrete.StaysUntilRemoved;
            }

            return condition?.Template is ConditionTemplate template && template.PersistsUntilRemoved;
        }

        private ConditionPayload CreatePayload(float deltaTime)
        {
            return new ConditionPayload(this, deltaTime);
        }

        private EffectContext CreateContext(GameObject source, ICondition condition, float deltaTime)
        {
            return new EffectContext
            {
                Source = source != null ? source : this.gameObject,
                Target = this,
                DeltaTime = deltaTime,
                Condition = condition,
            };
        }

        private void NotifyApplied(ICondition condition, GameObject source)
        {
            if (condition is Condition concrete)
            {
                concrete.OnApplied(this.CreatePayload(0f));
                return;
            }

            condition.OnApplied(this.CreateContext(source, condition, 0f));
        }

        private void NotifyTicked(ICondition condition, GameObject source, float deltaTime)
        {
            if (condition is Condition concrete)
            {
                concrete.OnTicked(this.CreatePayload(deltaTime));
                return;
            }

            condition.OnTicked(this.CreateContext(source, condition, deltaTime));
        }

        private void NotifyExpired(ICondition condition, GameObject source)
        {
            if (condition is Condition concrete)
            {
                concrete.OnExpired(this.CreatePayload(0f));
                return;
            }

            condition.OnExpired(this.CreateContext(source, condition, 0f));
        }

        private void NotifyDispelled(ICondition condition, GameObject source)
        {
            if (condition is Condition concrete)
            {
                concrete.OnDispelled(this.CreatePayload(0f));
                return;
            }

            condition.OnDispelled(this.CreateContext(source, condition, 0f));
        }

        private void NotifyRemoved(ICondition condition, GameObject source)
        {
            if (condition is Condition concrete)
            {
                concrete.OnRemoved(this.CreatePayload(0f));
                return;
            }

            condition.OnRemoved(this.CreateContext(source, condition, 0f));
        }
    }
}
