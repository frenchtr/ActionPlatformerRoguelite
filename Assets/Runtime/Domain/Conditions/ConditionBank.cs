using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Holds <see cref="ICondition"/> instances for an entity.
    /// Owns the lifecycle clock and tick cadence. Conditions keep no timer.
    /// A template that persists until removed is ticked, but only leaves through remove, dispel, or clear.
    /// </summary>
    public sealed class ConditionBank : MonoBehaviour, IConditionBank, IEffectSource
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private float tickCadence = 1f;

        private readonly List<ICondition> conditions = new();
        private readonly Dictionary<ICondition, float> tickAccumulators = new();

        public IReadOnlyList<ICondition> Conditions => this.conditions;

        /// <summary>
        /// Default seconds between ticks when a template interval is missing.
        /// </summary>
        public float TickCadence => this.tickCadence > 0f ? this.tickCadence : 1f;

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

        public ICondition Apply(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f)
        {
            if (template == null)
            {
                return null;
            }

            var currentCount = this.Count(template);
            ICondition result = null;

            if (currentCount < template.MaxStacks)
            {
                var condition = template.Create(source, originator, this, magnitude);
                if (condition == null)
                {
                    return null;
                }

                this.conditions.Add(condition);
                this.tickAccumulators[condition] = 0f;
                this.NotifyApplied(condition);
                result = condition;
            }
            else
            {
                result = this.FindFirst(template);
            }

            if (template.StackRefreshMode == ConditionStackRefreshMode.RefreshAll)
            {
                this.RefreshAllTimes(template, template.Duration);
            }

            this.PublishChanged();
            return result;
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

            var template = condition.Template;
            if (template != null && template.DispelStackMode == ConditionDispelStackMode.All)
            {
                return this.DispelGroup(template);
            }

            return this.DispelOne(condition);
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
                if (PersistsUntilRemoved(condition))
                {
                    this.AdvanceTicks(condition, deltaTime);
                    continue;
                }

                condition.Time -= deltaTime;
                this.AdvanceTicks(condition, deltaTime);
                if (condition.Time > 0f)
                {
                    continue;
                }

                this.NotifyExpired(condition);
                this.RemoveAt(i, notify: true);
            }
        }

        public void ArmLatestTick(IConditionTemplate template, float bonus)
        {
            if (template == null || bonus == 0f)
            {
                return;
            }

            for (var i = this.conditions.Count - 1; i >= 0; i--)
            {
                if (this.conditions[i] is Condition condition
                    && ReferenceEquals(condition.Template, template))
                {
                    condition.AddMagnitude(bonus);
                    return;
                }
            }
        }

        public int Count(IConditionTemplate template)
        {
            if (template == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < this.conditions.Count; i++)
            {
                if (SameTemplate(this.conditions[i].Template, template))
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

        private bool DispelGroup(IConditionTemplate template)
        {
            var members = new List<ICondition>();
            for (var i = this.conditions.Count - 1; i >= 0; i--)
            {
                if (SameTemplate(this.conditions[i].Template, template))
                {
                    members.Add(this.conditions[i]);
                }
            }

            var dispelled = false;
            for (var i = 0; i < members.Count; i++)
            {
                if (this.DispelOne(members[i]))
                {
                    dispelled = true;
                }
            }

            return dispelled;
        }

        private bool DispelOne(ICondition condition)
        {
            if (condition == null || this.conditions.IndexOf(condition) < 0)
            {
                return false;
            }

            this.NotifyDispelled(condition);

            if (this.conditions.IndexOf(condition) < 0)
            {
                return true;
            }

            return this.Remove(condition);
        }

        private void RefreshAllTimes(IConditionTemplate template, float duration)
        {
            for (var i = 0; i < this.conditions.Count; i++)
            {
                var condition = this.conditions[i];
                if (SameTemplate(condition.Template, template))
                {
                    condition.Time = duration;
                }
            }
        }

        private void AdvanceTicks(ICondition condition, float deltaTime)
        {
            var interval = this.ResolveTickInterval(condition);
            this.tickAccumulators.TryGetValue(condition, out var accumulator);
            accumulator += deltaTime;
            if (accumulator < interval)
            {
                this.tickAccumulators[condition] = accumulator;
                return;
            }

            var ticks = Mathf.FloorToInt(accumulator / interval);
            accumulator -= ticks * interval;
            this.tickAccumulators[condition] = accumulator;
            for (var tick = 0; tick < ticks; tick++)
            {
                this.NotifyTicked(condition, interval);
            }
        }

        private float ResolveTickInterval(ICondition condition)
        {
            if (condition?.Template != null && condition.Template.TickInterval > 0f)
            {
                return condition.Template.TickInterval;
            }

            return this.TickCadence;
        }

        private void RemoveAt(int index, bool notify)
        {
            var condition = this.conditions[index];
            this.conditions.RemoveAt(index);
            this.tickAccumulators.Remove(condition);

            // Every exit calls Remove: after Expire, after Dispel, or on its own for teardown.
            this.NotifyRemoved(condition);

            if (notify)
            {
                this.PublishChanged();
            }
        }

        private void PublishChanged()
        {
            this.Bus?.Publish(new ConditionBankChangedSignal { Bank = this });
        }

        private ICondition FindFirst(IConditionTemplate template)
        {
            for (var i = 0; i < this.conditions.Count; i++)
            {
                if (SameTemplate(this.conditions[i].Template, template))
                {
                    return this.conditions[i];
                }
            }

            return null;
        }

        private static bool PersistsUntilRemoved(ICondition condition)
        {
            if (condition is Condition concrete)
            {
                return concrete.StaysUntilRemoved;
            }

            return condition?.Template != null && condition.Template.PersistsUntilRemoved;
        }

        private static bool SameTemplate(IConditionTemplate left, IConditionTemplate right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            return left is Object leftObject
                && right is Object rightObject
                && leftObject == rightObject;
        }

        private ConditionContext CreateContext(float deltaTime)
        {
            return new ConditionContext(this, deltaTime);
        }

        private void NotifyApplied(ICondition condition)
        {
            condition.Apply(this.CreateContext(0f));
        }

        private void NotifyTicked(ICondition condition, float deltaTime)
        {
            condition.Tick(this.CreateContext(deltaTime));
        }

        private void NotifyExpired(ICondition condition)
        {
            condition.Expire(this.CreateContext(0f));
        }

        private void NotifyDispelled(ICondition condition)
        {
            condition.Dispel(this.CreateContext(0f));
        }

        private void NotifyRemoved(ICondition condition)
        {
            condition.Remove(this.CreateContext(0f));
        }
    }
}
