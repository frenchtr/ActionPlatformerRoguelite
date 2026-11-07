using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar
{
    public class HealthBar : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour entity;
        [SerializeField]
        private HealthBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private HealthBarPresenter presenter;
        
        private void Awake()
        {
            this.presenter = new HealthBarPresenter(this.view, this.signalBus, this.entity);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter.Dispose();
        }
    }
}
