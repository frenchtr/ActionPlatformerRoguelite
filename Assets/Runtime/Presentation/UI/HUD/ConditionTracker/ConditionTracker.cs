using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ConditionTracker
{
    public class ConditionTracker : MonoBehaviour
    {
        [SerializeField]
        private ConditionBank bank;

        [SerializeField]
        private ConditionTrackerView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        private ConditionTrackerPresenter presenter;

        private void Start()
        {
            if (this.bank == null && this.playerService?.Player?.Root != null)
            {
                this.bank = this.playerService.Player.Root.GetComponent<ConditionBank>();
            }

            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[ConditionTracker] View or signal bus is not assigned.", this);
                return;
            }

            this.presenter = new ConditionTrackerPresenter(this.view, this.signalBus, this.bank);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
