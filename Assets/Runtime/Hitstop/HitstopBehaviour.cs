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
    /// Uses a hold + eased release so the dip reads as weight, not a hitch.
    /// </summary>
    public sealed class HitstopBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableTimeService timeService;

        [Header("Player damaged")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float playerScale = 0.2f;

        [SerializeField]
        private float playerHold = 0.045f;

        [SerializeField]
        private float playerRelease = 0.06f;

        [Header("Elite / boss damaged")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float eliteOrBossScale = 0.16f;

        [SerializeField]
        private float eliteOrBossHold = 0.055f;

        [SerializeField]
        private float eliteOrBossRelease = 0.07f;

        [Header("Normal enemy damaged")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float normalScale = 0.55f;

        [SerializeField]
        private float normalHold = 0.02f;

        [SerializeField]
        private float normalRelease = 0.03f;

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
                return;
            }

            this.ApplyHitstopScope(this.hitstop.CurrentScale);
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

            this.GetProfile(tier, out var scale, out var hold, out var release);
            this.hitstop.Request(scale, hold, release);
            if (!this.hitstop.IsActive)
            {
                return;
            }

            this.ApplyHitstopScope(this.hitstop.CurrentScale);
        }

        private void GetProfile(
            HitstopTier tier,
            out float scale,
            out float hold,
            out float release)
        {
            switch (tier)
            {
                case HitstopTier.Player:
                    scale = this.playerScale;
                    hold = this.playerHold;
                    release = this.playerRelease;
                    break;
                case HitstopTier.EliteOrBoss:
                    scale = this.eliteOrBossScale;
                    hold = this.eliteOrBossHold;
                    release = this.eliteOrBossRelease;
                    break;
                default:
                    scale = this.normalScale;
                    hold = this.normalHold;
                    release = this.normalRelease;
                    break;
            }
        }

        private void ApplyHitstopScope(float scale)
        {
            var time = this.TimeService;
            if (time == null || time.IsPaused)
            {
                return;
            }

            time.BeginScope(TimeScopeIds.Hitstop, scale, TimeScopePriorities.Hitstop);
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
