using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hitstop
{
    /// <summary>
    /// Applies a short global hitstop scope when damage lands.
    /// </summary>
    public sealed class HitstopBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableTimeService timeService;

        [Header("Placeholders")]
        [Range(0f, 1f)]
        [SerializeField]
        private float playerScale = 0.05f;

        [SerializeField]
        private float playerDuration = 0.06f;

        [Range(0f, 1f)]
        [SerializeField]
        private float eliteOrBossScale = 0.05f;

        [SerializeField]
        private float eliteOrBossDuration = 0.05f;

        [Range(0f, 1f)]
        [SerializeField]
        private float normalScale = 0.35f;

        [SerializeField]
        private float normalDuration = 0.02f;

        private readonly Hitstop hitstop = new();

        private ISignalBus Bus => this.signalBus;

        private ITimeService TimeService => this.timeService;

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.CancelHitstop();
        }

        private void Update()
        {
            var time = this.TimeService;
            if (time == null)
            {
                return;
            }

            if (time.IsPaused)
            {
                if (this.hitstop.IsActive)
                {
                    this.CancelHitstop();
                }

                return;
            }

            if (!this.hitstop.IsActive)
            {
                return;
            }

            this.hitstop.Tick(UnityEngine.Time.unscaledDeltaTime);
            if (!this.hitstop.IsActive)
            {
                this.ClearHitstopScope();
            }
        }

        private void OnDamaged(DamagedSignal signal)
        {
            var time = this.TimeService;
            if (time == null || time.IsPaused)
            {
                return;
            }

            var tier = Classify(signal.Target, this.playerService);
            if (tier == HitstopTier.None)
            {
                return;
            }

            this.GetProfile(tier, out var scale, out var duration);
            this.hitstop.Request(scale, duration);
            if (!this.hitstop.IsActive)
            {
                return;
            }

            this.EnsureHitstopScope(this.hitstop.Scale);
        }

        private void GetProfile(HitstopTier tier, out float scale, out float duration)
        {
            switch (tier)
            {
                case HitstopTier.Player:
                    scale = this.playerScale;
                    duration = this.playerDuration;
                    break;
                case HitstopTier.EliteOrBoss:
                    scale = this.eliteOrBossScale;
                    duration = this.eliteOrBossDuration;
                    break;
                default:
                    scale = this.normalScale;
                    duration = this.normalDuration;
                    break;
            }
        }

        private void EnsureHitstopScope(float scale)
        {
            var time = this.TimeService;
            if (time == null || time.IsPaused)
            {
                return;
            }

            // BeginScope replaces any existing hitstop id — no dispose needed.
            time.BeginScope(
                TimeScopeIds.Hitstop,
                scale,
                TimeScopePriorities.Hitstop);
        }

        private void ClearHitstopScope()
        {
            this.TimeService?.ClearScope(TimeScopeIds.Hitstop);
        }

        private void CancelHitstop()
        {
            this.hitstop.Cancel();
            this.ClearHitstopScope();
        }

        internal static HitstopTier Classify(IHasHealth target, IPlayerService playerService)
        {
            if (target == null)
            {
                return HitstopTier.None;
            }

            var playerHealth = playerService?.Player?.Health;
            if (playerHealth != null && ReferenceEquals(target, playerHealth))
            {
                return HitstopTier.Player;
            }

            if (target is not Component component)
            {
                return HitstopTier.Normal;
            }

            if (component.GetComponentInParent<BossMarker>() != null
                || component.GetComponentInParent<IBoss>() != null)
            {
                return HitstopTier.EliteOrBoss;
            }

            if (component.GetComponentInParent<EliteMarker>() != null)
            {
                return HitstopTier.EliteOrBoss;
            }

            return HitstopTier.Normal;
        }
    }
}
