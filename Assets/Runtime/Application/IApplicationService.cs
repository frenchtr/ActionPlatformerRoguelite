using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    public interface IApplicationService
    {
        IRunSession RunSession { get; }

        IMetaProgressionService MetaProgression { get; }

        ISignalBus SignalBus { get; }

        IUIService UIService { get; }

        /// <summary>
        /// In-run gold bound from the player wallet. Null until gameplay binds it.
        /// </summary>
        IGoldWallet GoldWallet { get; }

        /// <summary>
        /// Run lifecycle bound from the Gameplay run adapter. Null until gameplay binds it.
        /// </summary>
        IRunLifecycle RunLifecycle { get; }

        /// <summary>
        /// Player root transform bound from the Gameplay scene. Null until gameplay binds it.
        /// </summary>
        Transform PlayerRoot { get; }

        /// <summary>
        /// Player health bound from the Gameplay scene. Null until gameplay binds it.
        /// </summary>
        HealthBehaviour PlayerHealth { get; }

        /// <summary>
        /// Player offering host bound from the Gameplay scene. Null until gameplay binds it.
        /// </summary>
        OfferingHostBehaviour OfferingHost { get; }
    }
}
