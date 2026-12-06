using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Services and lifecycle callbacks for one <see cref="AttackTimeline"/>.
    /// The owning verb shell fills this in. The timeline does not search the enemy root.
    /// </summary>
    public sealed class AttackTimelineHost
    {
        public Func<bool> IsParryable = () => true;

        public Func<float> MinTelegraphDuration = () => 0.25f;

        public Func<float> TrackingLockWindow = () => 0.25f;

        public Func<float> PreImpactDefenseWindow = () => 0.35f;

        public Func<bool> HideTelegraphOnActiveEnter = () => true;

        public Func<AttackIndicatorOrigin> IndicatorGrowthOrigin = () => AttackIndicatorOrigin.Center;

        public Func<CombatMoveId> MoveId = () => CombatMoveId.None;

        public Func<Vector3> WorldPosition = () => Vector3.zero;

        public Func<ISignalBus> Bus = () => null;

        public Func<AttackTelegraphVisual> TelegraphVisual = () => null;

        public Func<AttackActiveFeedback> AttackFeedback = () => null;

        public Func<ParryWindowIndicator> ParryWindowIndicator = () => null;

        public Func<IParryableAttack> Parryable = () => null;

        public List<IParryableAttack> ParryableRegistry;

        public Action StopLocomotion = () => { };

        public Action CancelExternalMotion = () => { };

        public Action<float, bool> OnTelegraphTick = (_, _) => { };

        public Action OnActiveEnter = () => { };

        public Action<float> OnActiveTick = _ => { };

        public Action OnRecoveryEnter = () => { };

        public Action OnCompleted = () => { };

        public Action OnCancelled = () => { };

        public Action<AttackDeflectedSignal> OnDeflected = _ => { };

        public Action<EnemyAttackPhaseSignal> PhasePublished = _ => { };
    }

    /// <summary>
    /// Plain clock host for one enemy verb. <see cref="TelegraphAttackScheduler"/> stays the timer.
    /// Seven verbs share one root, so each shell owns its own timeline instead of a shared component.
    /// </summary>
    public sealed class AttackTimeline
    {
        private readonly TelegraphAttackScheduler scheduler;
        private readonly HashSet<int> hitTargetsThisSwing;
        private IParryableAttack registeredAttack;
        private bool registeredAsParryable;
        private IAttackIndicator activeAttackIndicator;

        public AttackTimeline(TelegraphAttackScheduler scheduler, HashSet<int> hitTargetsThisSwing)
        {
            this.scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            this.hitTargetsThisSwing = hitTargetsThisSwing ?? throw new ArgumentNullException(nameof(hitTargetsThisSwing));
        }

        public AttackTimelineHost Host { get; } = new();

        public TelegraphAttackScheduler Scheduler => this.scheduler;

        public HashSet<int> HitTargetsThisSwing => this.hitTargetsThisSwing;

        public IAttackIndicator ActiveAttackIndicator
        {
            get => this.activeAttackIndicator;
            set => this.activeAttackIndicator = value;
        }

        public void Tick(float deltaTime)
        {
            if (!this.scheduler.IsBusy)
            {
                return;
            }

            this.scheduler.Tick(deltaTime);

            if (this.scheduler.Phase == AttackExecutionPhase.Telegraph)
            {
                var canTrackPlayer = this.scheduler.Remaining > this.Host.TrackingLockWindow();
                this.Host.OnTelegraphTick(deltaTime, canTrackPlayer);
                this.UpdateParryWindowIndicator();
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.UnregisterParryable();
                this.Host.ParryWindowIndicator()?.Hide();
                if (this.Host.HideTelegraphOnActiveEnter())
                {
                    this.Host.TelegraphVisual()?.PlayImpactAndHide();
                    this.activeAttackIndicator = null;
                }
                else
                {
                    this.Host.TelegraphVisual()?.HoldAtFullSize();
                }

                this.hitTargetsThisSwing.Clear();
                this.PublishAttackPhase(AttackExecutionPhase.Active);
                this.Host.OnActiveEnter();
            }

            if (this.scheduler.Phase == AttackExecutionPhase.Active)
            {
                this.Host.OnActiveTick(deltaTime);
            }

            if (this.scheduler.JustEnteredRecovery)
            {
                this.Host.AttackFeedback()?.HideActive();
                this.Host.OnRecoveryEnter();
            }

            if (this.scheduler.JustCompleted)
            {
                this.FinishCycle();
                this.Host.OnCompleted();
            }
        }

        public void BeginScheduledAttack(float telegraphDuration, float activeDuration, float recoveryDuration)
        {
            this.Host.StopLocomotion();
            this.hitTargetsThisSwing.Clear();
            this.scheduler.Begin(
                Mathf.Max(this.Host.MinTelegraphDuration(), telegraphDuration),
                Mathf.Max(0.01f, activeDuration),
                Mathf.Max(0f, recoveryDuration),
                Mathf.Max(0f, this.Host.PreImpactDefenseWindow()));
            this.RegisterParryable();
            this.PublishAttackPhase(AttackExecutionPhase.Telegraph);
        }

        public void Cancel()
        {
            this.UnregisterParryable();
            this.Host.ParryWindowIndicator()?.Hide();
            this.scheduler.Cancel();
            this.hitTargetsThisSwing.Clear();
            this.Host.TelegraphVisual()?.HideAll();
            this.activeAttackIndicator = null;
            this.Host.AttackFeedback()?.HideActive();
            this.Host.CancelExternalMotion();
            this.Host.OnCancelled();
        }

        public void EnsureUnregistered()
        {
            this.UnregisterParryable();
        }

        public void ShowTelegraph(Vector3 worldCenter, Vector3 size)
        {
            var visual = this.Host.TelegraphVisual();
            if (visual == null)
            {
                this.activeAttackIndicator = null;
                return;
            }

            if (this.activeAttackIndicator == null || !this.activeAttackIndicator.IsShowing)
            {
                this.activeAttackIndicator = visual.Acquire(this.Host.MoveId());
            }

            this.activeAttackIndicator.Show(
                worldCenter,
                size,
                this.scheduler.TelegraphDuration,
                this.Host.IndicatorGrowthOrigin());
        }

        public void UpdateTelegraphLayout(Vector3 worldCenter, Vector3 size)
        {
            if (this.activeAttackIndicator != null && this.activeAttackIndicator.IsShowing)
            {
                this.activeAttackIndicator.Show(
                    worldCenter,
                    size,
                    this.scheduler.TelegraphDuration,
                    this.Host.IndicatorGrowthOrigin());
            }
            else
            {
                this.ShowTelegraph(worldCenter, size);
            }
        }

        private void FinishCycle()
        {
            this.UnregisterParryable();
            this.Host.ParryWindowIndicator()?.Hide();
            this.Host.TelegraphVisual()?.HideAll();
            this.activeAttackIndicator = null;
            this.Host.AttackFeedback()?.HideActive();
        }

        private void UpdateParryWindowIndicator()
        {
            var indicator = this.Host.ParryWindowIndicator();
            if (indicator == null)
            {
                return;
            }

            if (!this.Host.IsParryable() || !this.scheduler.IsInPreImpactDefenseWindow)
            {
                indicator.Hide();
                return;
            }

            indicator.Show(
                this.scheduler.RemainingPreImpactDefenseWindow,
                this.Host.PreImpactDefenseWindow());
        }

        private void PublishAttackPhase(AttackExecutionPhase phase)
        {
            var signal = new EnemyAttackPhaseSignal
            {
                MoveId = this.Host.MoveId(),
                Phase = phase,
                WorldPosition = this.Host.WorldPosition(),
            };

            this.Host.Bus()?.Publish(signal);
            this.Host.PhasePublished(signal);
        }

        private void RegisterParryable()
        {
            var attack = this.Host.Parryable();
            var registry = this.Host.ParryableRegistry;
            if (attack == null || registry == null || !this.Host.IsParryable() || this.registeredAsParryable)
            {
                return;
            }

            registry.Add(attack);
            this.registeredAttack = attack;
            this.registeredAsParryable = true;
        }

        private void UnregisterParryable()
        {
            if (!this.registeredAsParryable)
            {
                return;
            }

            this.Host.ParryableRegistry?.Remove(this.registeredAttack);
            this.registeredAttack = null;
            this.registeredAsParryable = false;
        }
    }
}
