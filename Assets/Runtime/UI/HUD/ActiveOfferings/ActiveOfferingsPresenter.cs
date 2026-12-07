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
            this.view?.Show(Array.Empty<Sprite>());
        }

        public void Dispose()
        {
            this.signalBus?.Unsubscribe<OfferingBuildChangedSignal>(this.OnBuildChanged);
        }

        private void OnBuildChanged(OfferingBuildChangedSignal signal)
        {
            var build = signal.Build;
            var icons = new List<Sprite>(build?.Count ?? 0);
            if (build != null)
            {
                for (var i = 0; i < build.Count; i++)
                {
                    var icon = build[i].Icon;
                    if (icon != null)
                    {
                        icons.Add(icon);
                    }
                }
            }

            this.view?.Show(icons);
        }
    }
}
