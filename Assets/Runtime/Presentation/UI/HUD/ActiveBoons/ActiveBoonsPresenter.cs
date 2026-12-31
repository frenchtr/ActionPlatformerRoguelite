using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ActiveBoons
{
    public class ActiveBoonsPresenter
    {
        private readonly IActiveBoonsView view;
        private readonly ISignalBus signalBus;

        public ActiveBoonsPresenter(IActiveBoonsView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus?.Subscribe<BoonBuildChangedSignal>(this.OnBuildChanged);
            this.view?.Show(Array.Empty<BoonIconState>());
        }

        public void Dispose()
        {
            this.signalBus?.Unsubscribe<BoonBuildChangedSignal>(this.OnBuildChanged);
        }

        private void OnBuildChanged(BoonBuildChangedSignal signal)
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
                    stack.ShowRarity |= choice.ShowRarity;
                    if (choice.ShowRarity)
                    {
                        stack.Rarity = choice.Rarity;
                        stack.RankCap = choice.RankCap;
                    }
                    if (stack.Icon == null && choice.Icon != null)
                    {
                        stack.Icon = choice.Icon;
                    }
                }
            }

            var icons = new List<BoonIconState>(order.Count);
            for (var i = 0; i < order.Count; i++)
            {
                var id = order[i];
                var stack = stacks[id];
                if (stack.Icon == null)
                {
                    continue;
                }

                icons.Add(new BoonIconState(id, stack.Icon, stack.Count, stack.ShowRarity, stack.Rarity, stack.RankCap));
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

            public bool ShowRarity { get; set; }

            public BoonRarity Rarity { get; set; }

            public int RankCap { get; set; }
        }
    }
}
