using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    public class ConditionTrackerPresenter
    {
        private readonly IConditionTrackerView view;
        private readonly ISignalBus signalBus;
        private readonly IConditionBank bank;
        private readonly List<string> positiveOrder = new();
        private readonly List<string> negativeOrder = new();
        private readonly Dictionary<string, Group> groups = new();

        public ConditionTrackerPresenter(IConditionTrackerView view, ISignalBus signalBus, IConditionBank bank)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.bank = bank;
        }

        public void Initialize()
        {
            this.signalBus?.Subscribe<ConditionBankChangedSignal>(this.OnChanged);
            this.PublishView();
        }

        public void Dispose()
        {
            this.signalBus?.Unsubscribe<ConditionBankChangedSignal>(this.OnChanged);
        }

        private void OnChanged(ConditionBankChangedSignal signal)
        {
            if (signal.Bank != this.bank)
            {
                return;
            }

            this.PublishView();
        }

        private void PublishView()
        {
            this.groups.Clear();
            var conditions = this.bank?.Conditions;
            if (conditions != null)
            {
                for (var i = 0; i < conditions.Count; i++)
                {
                    var condition = conditions[i];
                    var template = condition?.Template;
                    if (!IsTracked(condition, template))
                    {
                        continue;
                    }

                    if (!this.groups.TryGetValue(condition.TemplateId, out var group))
                    {
                        group = new Group(template);
                        this.groups.Add(condition.TemplateId, group);
                    }

                    group.Add(condition.RemainingDuration);
                }
            }

            Retain(this.positiveOrder, this.groups, ConditionPolarity.Positive);
            Retain(this.negativeOrder, this.groups, ConditionPolarity.Negative);
            AppendNew(this.positiveOrder, conditions, ConditionPolarity.Positive);
            AppendNew(this.negativeOrder, conditions, ConditionPolarity.Negative);

            this.view.Show(
                this.Build(this.positiveOrder),
                this.Build(this.negativeOrder));
        }

        private List<ConditionIconState> Build(List<string> order)
        {
            var icons = new List<ConditionIconState>(order.Count);
            for (var i = 0; i < order.Count; i++)
            {
                if (!this.groups.TryGetValue(order[i], out var group))
                {
                    continue;
                }

                var template = group.Template;
                icons.Add(new ConditionIconState(
                    order[i],
                    template.Icon,
                    group.Count,
                    group.Soonest,
                    template.Duration,
                    template.DisplayName,
                    template.Description));
            }

            return icons;
        }

        private static void Retain(
            List<string> order,
            Dictionary<string, Group> groups,
            ConditionPolarity side)
        {
            for (var i = order.Count - 1; i >= 0; i--)
            {
                if (!groups.TryGetValue(order[i], out var group) || group.Template.Polarity != side)
                {
                    order.RemoveAt(i);
                }
            }
        }

        private static void AppendNew(
            List<string> order,
            IReadOnlyList<ICondition> conditions,
            ConditionPolarity side)
        {
            if (conditions == null)
            {
                return;
            }

            for (var i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                var template = condition?.Template;
                if (!IsTracked(condition, template) || template.Polarity != side)
                {
                    continue;
                }

                if (!order.Contains(condition.TemplateId))
                {
                    order.Add(condition.TemplateId);
                }
            }
        }

        private static bool IsTracked(ICondition condition, IConditionTemplate template)
        {
            return template != null
                && !template.Hidden
                && !string.IsNullOrEmpty(condition.TemplateId);
        }

        private sealed class Group
        {
            public Group(IConditionTemplate template)
            {
                this.Template = template;
                this.Soonest = float.PositiveInfinity;
            }

            public IConditionTemplate Template { get; }

            public int Count { get; private set; }

            public float Soonest { get; private set; }

            public void Add(float remaining)
            {
                this.Count++;
                if (remaining < this.Soonest)
                {
                    this.Soonest = remaining;
                }
            }
        }
    }
}
