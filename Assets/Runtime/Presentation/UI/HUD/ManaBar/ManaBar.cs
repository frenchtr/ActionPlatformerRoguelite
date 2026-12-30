using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ManaBar
{
    public class ManaBar : MonoBehaviour
    {
        [SerializeField]
        private ManaBehaviour entity;
        [SerializeField]
        private ManaBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private ManaBarPresenter presenter;

        private void Awake()
        {
            this.presenter = new ManaBarPresenter(this.view, this.signalBus, this.entity);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter.Dispose();
        }
    }
}
