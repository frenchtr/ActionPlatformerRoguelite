using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Boss arming content. Combat-armed and player-engaged stay two facts;
    /// <see cref="BossEncounterStartedSignal"/> is published here, not by the session.
    /// </summary>
    public sealed class BossArmScript : IEncounterScript
    {
        private readonly BossEncounterActivator host;
        private readonly BossEncounterState encounterState = new();
        private EncounterClearTracker tracker;
        private bool clearTrackingStarted;
        private bool registeredBoss;

        public BossArmScript(BossEncounterActivator host)
        {
            this.host = host;
        }

        public void AttachTracker(EncounterClearTracker clearTracker)
        {
            this.tracker = clearTracker;
        }

        public bool IsCleared => this.registeredBoss && this.tracker != null && this.tracker.TrackedAliveCount == 0;

        public bool SuppressClearPublish => false;

        public void OnSessionArmed()
        {
            this.host.InjectPlayerIntoTargetContext();
            this.host.SetCombatEnabled(true);
            this.host.RefreshCombatSensors();
            Debug.Log("[BossEncounterActivator] Boss armed — inhabitants unlocked / player entered", this.host);

            this.BeginClearTracking();
            var started = this.encounterState.NotifyArmed();
            if (this.host.PlayerAlreadyInside)
            {
                started = this.encounterState.NotifyPlayerEntered() || started;
            }

            this.PublishIfStarted(started);
        }

        public void Tick(float deltaTime)
        {
        }

        public void OnCombatantDied()
        {
        }

        public void OnPlayerEnteredRoom()
        {
            this.PublishIfStarted(this.encounterState.NotifyPlayerEntered());
        }

        private void BeginClearTracking()
        {
            if (this.clearTrackingStarted)
            {
                return;
            }

            this.clearTrackingStarted = true;
            this.tracker?.Reset();

            var boss = this.host.GetComponent<HealthBehaviour>();
            if (boss == null)
            {
                Debug.LogError(
                    "[BossEncounterActivator] Boss armed without HealthBehaviour — room clear will stall.",
                    this.host);
                return;
            }

            this.tracker?.Register(boss.GetEntityId());
            this.registeredBoss = true;
        }

        private void PublishIfStarted(bool started)
        {
            if (!started)
            {
                return;
            }

            var boss = this.host.GetComponent<HealthBehaviour>();
            var bus = this.host.SignalBus;
            if (bus == null || boss == null)
            {
                Debug.LogWarning(
                    "[BossEncounterActivator] Encounter started but no signal bus or HealthBehaviour; HUD will not show.",
                    this.host);
                return;
            }

            bus.Publish(new BossEncounterStartedSignal
            {
                RoomId = this.host.ResolveRoomId(),
                Boss = boss,
                BossName = this.host.gameObject.name,
            });
        }
    }
}
