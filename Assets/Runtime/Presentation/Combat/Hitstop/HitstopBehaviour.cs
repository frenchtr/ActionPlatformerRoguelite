using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.Hitstop
{
    /// <summary>
    /// Applies a short composed <see cref="TimeClock"/> scope when hits land.
    /// Subtle for chip / normal enemy hits; dramatic for timed block, parry, and heavy incoming verbs.
    /// Unscaled juice keeps playing. UI pause/running scopes stay independent.
    /// </summary>
    public sealed class HitstopBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableTimeService timeService;

        [Header("Subtle — normal enemies / small contacts")]
        [Range(0f, 1f)]
        [SerializeField]
        private float subtleScale = 0.2f;

        [SerializeField]
        private float subtleHold = 0.016f;

        [Header("Notable — light player hits / elite-boss outgoing")]
        [Range(0f, 1f)]
        [SerializeField]
        private float notableScale = 0.05f;

        [SerializeField]
        private float notableHold = 0.055f;

        [Header("Dramatic — timed block, parry, charge/slam/heavy")]
        [Range(0f, 1f)]
        [SerializeField]
        private float dramaticScale = 0.015f;

        [SerializeField]
        private float dramaticHold = 0.16f;

        private readonly Hitstop hitstop = new();

        private ITimeScope hitstopScope;
        private bool uiPaused;

        private ISignalBus Bus => this.signalBus;

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Subscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.Bus?.Subscribe<UiPauseChangedSignal>(this.OnUiPauseChanged);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Unsubscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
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
            this.Request(HitstopClassifier.Classify(signal, this.playerService));
        }

        private void OnCombatImpact(CombatImpactSignal signal)
        {
            this.Request(HitstopClassifier.Classify(signal, this.playerService));
        }

        private void OnAttackDeflected(AttackDeflectedSignal signal)
        {
            this.Request(HitstopClassifier.Classify(signal));
        }

        private void Request(HitstopProfile profile)
        {
            if (profile == HitstopProfile.None || this.uiPaused || this.ResolveClock() == null)
            {
                return;
            }

            this.GetProfile(profile, out var scale, out var hold);
            this.hitstop.Request(scale, hold);
            if (!this.hitstop.IsActive)
            {
                return;
            }

            this.ApplyHitstopScope(this.hitstop.CurrentScale);
        }

        private void GetProfile(HitstopProfile profile, out float scale, out float hold)
        {
            switch (profile)
            {
                case HitstopProfile.Dramatic:
                    scale = this.dramaticScale;
                    hold = this.dramaticHold;
                    break;
                case HitstopProfile.Notable:
                    scale = this.notableScale;
                    hold = this.notableHold;
                    break;
                default:
                    scale = this.subtleScale;
                    hold = this.subtleHold;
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
    }
}
