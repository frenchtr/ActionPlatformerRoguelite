using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Owns the shared encounter wallet for the run. A room clear fills it.
    /// A new run fills it again.
    /// </summary>
    public sealed class EncounterBudgetHost : MonoBehaviour
    {
        public static EncounterBudgetHost Instance { get; private set; }

        public static EncounterBudget Shared =>
            Instance != null ? Instance.Budget : null;

        [SerializeField]
        private int ceiling = EncounterBudget.DefaultCeiling;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private ISignalBus bus;

        public EncounterBudget Budget { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            this.Budget = new EncounterBudget(this.ceiling, this.ceiling);
        }

        private void OnEnable()
        {
            this.bus = this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;
            this.bus?.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
        }

        private void OnDisable()
        {
            this.bus?.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.bus = null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            _ = signal;
            this.Budget?.Fill();
        }
    }
}
