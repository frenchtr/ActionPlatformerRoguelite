using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss
{
    /// <summary>
    /// Boss arming content. Combat-armed and player-engaged stay two facts.
    /// Combat stays off until <see cref="BossEncounterBuildUp"/> ends.
    /// <see cref="BossEncounterStartedSignal"/> is published when that build-up starts.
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
            Debug.Log("[BossEncounterActivator] Boss armed — inhabitants unlocked / player entered", this.host);

            this.BeginClearTracking();
            var started = this.encounterState.NotifyArmed();
            if (this.host.PlayerAlreadyInside)
            {
                started = this.encounterState.NotifyPlayerEntered() || started;
            }

            this.StartEncounter(started);
        }

        public void Tick(float deltaTime)
        {
        }

        public void OnCombatantDied()
        {
        }

        public void OnPlayerEnteredRoom()
        {
            this.StartEncounter(this.encounterState.NotifyPlayerEntered());
        }

        private void StartEncounter(bool started)
        {
            if (!started)
            {
                return;
            }

            this.PlayBuildUp();
            this.PublishEncounterStarted();
        }

        private void PlayBuildUp()
        {
            var buildUp = this.host.GetComponent<BossEncounterBuildUp>();
            if (buildUp == null)
            {
                buildUp = this.host.GetComponentInChildren<BossEncounterBuildUp>(true);
            }

            if (buildUp == null)
            {
                this.host.BeginCombat();
                return;
            }

            buildUp.Play(this.host.BeginCombat);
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

        private void PublishEncounterStarted()
        {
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
