using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.GameOver
{
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour player;
        [SerializeField]
        private GameOverView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private GameOverPresenter presenter;

        private void Awake()
        {
            this.presenter = new GameOverPresenter(this.view, this.signalBus, this.player);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
