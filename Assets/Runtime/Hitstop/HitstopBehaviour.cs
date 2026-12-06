using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hitstop
{
    /// <summary>
    /// Applies a short composed <see cref="TimeClock"/> scope when hits land.
    /// Hard near-zero hold freezes gameplay for a readable impact photograph while
    /// unscaled juice (flashes, impulses) keeps playing. UI pause/running scopes stay independent.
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
        [Range(0f, 1f)]
        [SerializeField]
        private float playerScale = 0.02f;

        [SerializeField]
        private float playerHold = 0.09f;

        [Header("Elite / boss damaged")]
        [Range(0f, 1f)]
        [SerializeField]
        private float eliteOrBossScale = 0.02f;

        [SerializeField]
        private float eliteOrBossHold = 0.1f;

        [Header("Normal enemy damaged")]
        [Range(0f, 1f)]
        [SerializeField]
        private float normalScale = 0.05f;

        [SerializeField]
        private float normalHold = 0.035f;

        private readonly Hitstop hitstop = new();

        private ITimeScope hitstopScope;
        private bool uiPaused;

        private ISignalBus Bus => this.signalBus;

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Subscribe<UiPauseChangedSignal>(this.OnUiPauseChanged);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Unsubscribe<UiPauseChangedSignal>(this.OnUiPauseChanged);
            this.CancelHitstop();
        }

        private void Update()
        {
            if (this.uiPaused)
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

        private void OnUiPauseChanged(UiPauseChangedSignal signal)
        {
            this.uiPaused = signal.IsPaused;
            if (this.uiPaused)
            {
                this.CancelHitstop();
            }
        }

        private void OnDamaged(DamagedSignal signal)
        {
            this.RequestForTarget(signal.Target);
        }

        private void OnCombatImpact(CombatImpactSignal signal)
        {
            if (signal.Kind == CombatImpactKind.None)
            {
                return;
            }

            this.RequestForTarget(signal.Target);
        }

        private void RequestForTarget(IHasHealth target)
        {
            if (this.uiPaused || this.ResolveClock() == null)
            {
                return;
            }

            var tier = Classify(target, this.playerService);
            if (tier == HitstopTier.None)
            {
                return;
            }

            this.GetProfile(tier, out var scale, out var hold);
            this.hitstop.Request(scale, hold);
            if (!this.hitstop.IsActive)
            {
                return;
            }

            this.ApplyHitstopScope(this.hitstop.CurrentScale);
        }

        private void GetProfile(HitstopTier tier, out float scale, out float hold)
        {
            switch (tier)
            {
                case HitstopTier.Player:
                    scale = this.playerScale;
                    hold = this.playerHold;
                    break;
                case HitstopTier.EliteOrBoss:
                    scale = this.eliteOrBossScale;
                    hold = this.eliteOrBossHold;
                    break;
                default:
                    scale = this.normalScale;
                    hold = this.normalHold;
                    break;
            }
        }

        private void ApplyHitstopScope(float scale)
        {
            var clock = this.ResolveClock();
            if (clock == null || this.uiPaused)
            {
                return;
            }

            if (this.hitstopScope == null)
            {
                this.hitstopScope = clock.CreateScope(scale);
                return;
            }

            this.hitstopScope.SetScale(scale);
        }

        private void ClearHitstopScope()
        {
            this.hitstopScope?.Dispose();
            this.hitstopScope = null;
        }

        private void CancelHitstop()
        {
            this.hitstop.Cancel();
            this.ClearHitstopScope();
        }

        private TimeClock ResolveClock()
        {
            if (this.timeService == null)
            {
                return null;
            }

            this.timeService.Initialize();
            return this.timeService.Gameplay;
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
