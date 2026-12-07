using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public class ActiveOfferingsPresenter
    {
        private readonly IActiveOfferingsView view;
        private readonly ISignalBus signalBus;

        public ActiveOfferingsPresenter(IActiveOfferingsView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus?.Subscribe<OfferingBuildChangedSignal>(this.OnBuildChanged);
            this.view?.Show(Array.Empty<OfferingIconState>());
        }

        public void Dispose()
        {
            this.signalBus?.Unsubscribe<OfferingBuildChangedSignal>(this.OnBuildChanged);
        }

        private void OnBuildChanged(OfferingBuildChangedSignal signal)
        {
            var build = signal.Build;
            var order = new List<string>();
            var stacks = new Dictionary<string, Stack>();
            if (build != null)
            {
                for (var i = 0; i < build.Count; i++)
                {
                    var choice = build[i];
                    var id = StackId(choice);
                    if (string.IsNullOrEmpty(id))
                    {
                        continue;
                    }

                    if (!stacks.TryGetValue(id, out var stack))
                    {
                        stack = new Stack();
                        stacks.Add(id, stack);
                        order.Add(id);
                    }

                    stack.Count++;
                    if (stack.Icon == null && choice.Icon != null)
                    {
                        stack.Icon = choice.Icon;
                    }
                }
            }

            var icons = new List<OfferingIconState>(order.Count);
            for (var i = 0; i < order.Count; i++)
            {
                var id = order[i];
                var stack = stacks[id];
                if (stack.Icon == null)
                {
                    continue;
                }

                icons.Add(new OfferingIconState(id, stack.Icon, stack.Count));
            }

            this.view?.Show(icons);
        }

        private static string StackId(RunChoiceSummary choice)
        {
            if (!string.IsNullOrEmpty(choice.Id))
            {
                return choice.Id;
            }

            return choice.Title ?? string.Empty;
        }

        private sealed class Stack
        {
            public Sprite Icon { get; set; }

            public int Count { get; set; }
        }
    }
}
