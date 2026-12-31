using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Orchestrates the cast pipeline for a composed ability GameObject.
    /// </summary>
    public class Ability : MonoBehaviour
    {
        [SerializeField]
        private AbilityTrigger trigger;

        [SerializeField]
        private MonoBehaviour[] conditionComponents;

        [SerializeField]
        private MonoBehaviour[] costComponents;

        [SerializeField]
        private MonoBehaviour[] windupComponents;

        [SerializeField]
        private MonoBehaviour[] aimComponents;

        [SerializeField]
        private MonoBehaviour[] resolverComponents;

        [SerializeField]
        private MonoBehaviour deliveryComponent;

        [SerializeField]
        private MonoBehaviour[] effectComponents;

        [SerializeField]
        private MonoBehaviour[] recoveryComponents;

        [SerializeField]
        private MonoBehaviour[] endComponents;

        [SerializeField]
        private MonoBehaviour[] channelTickCostComponents;

        [SerializeField]
        private MonoBehaviour[] channelTickConditionComponents;

        private readonly AbilityContext context = new();
        private readonly List<IAbilityCondition> conditions = new();
        private readonly List<IAbilityCost> costs = new();
        private readonly List<IAbilityWindup> windups = new();
        private readonly List<IAbilityAim> aims = new();
        private readonly List<IAbilityTargetResolver> resolvers = new();
        private readonly List<IAbilityEffect> effects = new();
        private readonly List<IAbilityRecovery> recoveries = new();
        private readonly List<IAbilityEnd> ends = new();
        private readonly List<IAbilityCost> channelTickCosts = new();
        private readonly List<IAbilityCondition> channelTickConditions = new();
        private readonly List<IAbilityTickable> tickables = new();

        private AbilityCasterModule caster;
        private IAbilityDelivery delivery;
        private AbilityState state = AbilityState.Idle;
        private float stateTimeRemaining;
        private bool subscribed;
        private bool cachesBuilt;

        public AbilityState State => this.state;

        /// <summary>
        /// Seconds left in windup or recovery. The active hit keeps its own clock on the delivery.
        /// </summary>
        public float PhaseTimeRemaining =>
            this.state == AbilityState.Windup || this.state == AbilityState.Recovery
                ? Mathf.Max(0f, this.stateTimeRemaining)
                : 0f;

        public AbilityTrigger Trigger => this.trigger;

        public CooldownCost CooldownCost { get; private set; }

        public ChargeCost ChargeCost { get; private set; }

        public ManaCost ManaCost { get; private set; }

        public HealthCost HealthCost { get; private set; }

        public AbilityContext Context => this.context;

        /// <summary>
        /// Cast owner when no <see cref="AbilityCasterModule"/> is bound.
        /// Weapon equip points this at the weapon root.
        /// </summary>
        public GameObject OwnerOverride { get; set; }

        public void BindCaster(AbilityCasterModule module)
        {
            this.caster = module;
            this.EnsureWired();
            if (this.CooldownCost != null && module != null)
            {
                this.CooldownCost.Configure(module, module.SignalBus, this.CooldownCost.Duration);
            }

            if (this.ChargeCost != null && module != null)
            {
                this.ChargeCost.BindHud(module, module.SignalBus);
            }
        }

        /// <summary>
        /// Swaps <see cref="ManaCost"/> for <see cref="HealthCost"/> using the current mana amount.
        /// Cooldown and other costs stay wired.
        /// </summary>
        public void ConvertManaCostToHealthCost()
        {
            this.EnsureWired();

            var amount = this.ManaCost != null ? this.ManaCost.Amount : 25f;
            var healthCost = this.GetComponent<HealthCost>() ?? this.gameObject.AddComponent<HealthCost>();
            healthCost.Amount = amount;

            var manaCost = this.ManaCost ?? this.GetComponent<ManaCost>();
            this.conditionComponents = ReplaceCostComponent(this.conditionComponents, manaCost, healthCost);
            this.costComponents = ReplaceCostComponent(this.costComponents, manaCost, healthCost);

            if (manaCost != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Object.Destroy(manaCost);
                }
                else
                {
                    Object.DestroyImmediate(manaCost);
                }
            }

            this.cachesBuilt = false;
            this.RebuildCaches();
        }

        /// <summary>
        /// Swaps the authored <see cref="ManaCost"/> for <see cref="HealthCost"/> without destroying it.
        /// Passing <c>false</c> puts the mana cost back in the cast pipeline.
        /// </summary>
        public void SetSpendsHealthInsteadOfMana(bool spendHealth)
        {
            this.EnsureWired();

            var manaCost = this.GetComponent<ManaCost>();
            if (spendHealth)
            {
                if (manaCost == null)
                {
                    return;
                }

                var healthCost = this.GetComponent<HealthCost>() ?? this.gameObject.AddComponent<HealthCost>();
                healthCost.Amount = manaCost.Amount;
                healthCost.enabled = true;
                manaCost.enabled = false;
                this.conditionComponents = SwapBehaviour(this.conditionComponents, manaCost, healthCost);
                this.costComponents = SwapBehaviour(this.costComponents, manaCost, healthCost);
            }
            else
            {
                var healthCost = this.GetComponent<HealthCost>();
                if (manaCost != null)
                {
                    manaCost.enabled = true;
                }

                if (healthCost != null)
                {
                    healthCost.enabled = false;
                }

                this.conditionComponents = SwapBehaviour(this.conditionComponents, healthCost, manaCost);
                this.costComponents = SwapBehaviour(this.costComponents, healthCost, manaCost);
            }

            this.cachesBuilt = false;
            this.RebuildCaches();
        }

        private void Awake()
        {
            this.EnsureWired();
        }

        private void OnEnable()
        {
            this.EnsureWired();
            this.SubscribeTrigger();
        }

        private void OnDisable()
        {
            this.UnsubscribeTrigger();
        }

        public void Tick(float deltaTime)
        {
            this.EnsureWired();

            for (var i = 0; i < this.tickables.Count; i++)
            {
                this.tickables[i].Tick(deltaTime);
            }

            if (this.state == AbilityState.Windup || this.state == AbilityState.Channeling)
            {
                for (var i = 0; i < this.aims.Count; i++)
                {
                    this.aims[i].TickPreview(this.context, deltaTime);
                }
            }

            switch (this.state)
            {
                case AbilityState.Windup:
                    this.stateTimeRemaining -= deltaTime;
                    if (this.stateTimeRemaining <= 0f)
                    {
                        this.ExitWindup();
                        this.Fire();
                    }

                    break;

                case AbilityState.Firing:
                case AbilityState.Channeling:
                    this.delivery?.Tick(
                        this.context,
                        deltaTime,
                        this.ApplyEffects,
                        this.OnDeliveryComplete);
                    break;

                case AbilityState.Recovery:
                    this.stateTimeRemaining -= deltaTime;
                    if (this.stateTimeRemaining <= 0f)
                    {
                        this.ExitRecovery();
                        this.EndCast(cancelled: false);
                    }

                    break;
            }
        }

        public bool CanActivate()
        {
            return this.PassesConditions(reportDenial: false);
        }

        public bool TryActivate()
        {
            if (this.state != AbilityState.Idle)
            {
                return false;
            }

            if (!this.PassesConditions(reportDenial: true))
            {
                return false;
            }

            if (this.trigger is ChargeOnHoldTrigger chargeHold)
            {
                this.context.ChargeLevel = chargeHold.ChargeLevel;
            }

            var windupDuration = this.GetWindupDuration();
            if (windupDuration > 0f)
            {
                this.context.Phase = AbilityPhase.Windup;
                this.state = AbilityState.Windup;
                this.stateTimeRemaining = windupDuration;
                for (var i = 0; i < this.windups.Count; i++)
                {
                    this.windups[i].OnEnter(this.context);
                }

                return true;
            }

            this.Fire();
            return true;
        }

        public void RequestStop()
        {
            if (this.state == AbilityState.Windup)
            {
                this.CancelWindup("stopped");
                return;
            }

            if (this.state == AbilityState.Channeling || this.state == AbilityState.Firing)
            {
                this.delivery?.Stop(this.context);
            }
        }

        /// <summary>
        /// Ends windup or recovery this frame. The active hit ends only when
        /// <paramref name="includeActive"/> is set, and a cancelled delivery does not enter recovery.
        /// </summary>
        public bool CancelCast(bool includeActive)
        {
            this.EnsureWired();
            if (this.state == AbilityState.Idle)
            {
                return false;
            }

            if (!includeActive
                && (this.state == AbilityState.Firing || this.state == AbilityState.Channeling))
            {
                return false;
            }

            if (this.state == AbilityState.Windup)
            {
                this.CancelWindup("cancelled");
                return true;
            }

            if (this.state == AbilityState.Recovery)
            {
                this.context.WasCancelled = true;
                this.context.CancelReason = "cancelled";
                this.ExitRecovery();
                this.EndCast(cancelled: true);
                return true;
            }

            this.context.WasCancelled = true;
            this.context.CancelReason = "cancelled";
            this.delivery?.Stop(this.context);
            if (this.state != AbilityState.Idle)
            {
                this.EndCast(cancelled: true);
            }

            return true;
        }

        public void ResolveTargets(AbilityContext ctx)
        {
            ctx.Phase = AbilityPhase.Resolving;
            for (var i = 0; i < this.resolvers.Count; i++)
            {
                this.resolvers[i].Resolve(ctx);
            }
        }

        /// <summary>
        /// Auto-binds serialized phase component arrays from sibling components when left empty.
        /// </summary>
        public void AutoBindFromSiblings()
        {
            if (this.trigger == null)
            {
                this.trigger = this.GetComponent<AbilityTrigger>();
            }

            this.conditionComponents = FillIfEmpty(this.conditionComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityCondition));
            this.costComponents = FillIfEmpty(this.costComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityCost));
            this.windupComponents = FillIfEmpty(this.windupComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityWindup));
            this.aimComponents = FillIfEmpty(this.aimComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityAim));
            this.resolverComponents = FillIfEmpty(this.resolverComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityTargetResolver));
            this.effectComponents = FillIfEmpty(this.effectComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityEffect));
            this.recoveryComponents = FillIfEmpty(this.recoveryComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityRecovery));
            this.endComponents = FillIfEmpty(this.endComponents, this.GetComponents<MonoBehaviour>(), typeof(IAbilityEnd));

            if (this.deliveryComponent == null)
            {
                var behaviours = this.GetComponents<MonoBehaviour>();
                for (var i = 0; i < behaviours.Length; i++)
                {
                    if (behaviours[i] is IAbilityDelivery)
                    {
                        this.deliveryComponent = behaviours[i];
                        break;
                    }
                }
            }

            this.cachesBuilt = false;
            this.RebuildCaches();
        }

        private void Fire()
        {
            this.state = AbilityState.Firing;
            this.context.Phase = AbilityPhase.CommittingCosts;
            for (var i = 0; i < this.costs.Count; i++)
            {
                this.costs[i].Commit(this.context);
            }

            this.context.Phase = AbilityPhase.Aiming;
            for (var i = 0; i < this.aims.Count; i++)
            {
                this.aims[i].Commit(this.context);
            }

            this.ResolveTargets(this.context);

            this.context.Phase = AbilityPhase.Delivering;
            if (this.delivery is ChannelDelivery channel)
            {
                channel.SetTickHook(this.OnChannelTick);
                this.state = AbilityState.Channeling;
                this.context.Phase = AbilityPhase.Channeling;
            }

            if (this.delivery == null)
            {
                this.ApplyEffects();
                this.OnDeliveryComplete();
                return;
            }

            this.delivery.Deliver(this.context, this.ApplyEffects, this.OnDeliveryComplete);
        }

        private void OnChannelTick()
        {
            this.context.Phase = AbilityPhase.CheckingConditions;
            for (var i = 0; i < this.channelTickConditions.Count; i++)
            {
                if (!this.channelTickConditions[i].Evaluate(this.context))
                {
                    this.ReportDenial(this.channelTickConditions[i]);
                    this.context.WasCancelled = true;
                    this.context.CancelReason = "channel_tick_condition";
                    return;
                }
            }

            this.context.Phase = AbilityPhase.CommittingCosts;
            for (var i = 0; i < this.channelTickCosts.Count; i++)
            {
                this.channelTickCosts[i].Commit(this.context);
            }
        }

        private void ApplyEffects()
        {
            this.context.Phase = AbilityPhase.ApplyingEffects;
            for (var i = 0; i < this.effects.Count; i++)
            {
                this.effects[i].Apply(this.context);
            }
        }

        private void OnDeliveryComplete()
        {
            if (this.state == AbilityState.Idle)
            {
                return;
            }

            var recoveryDuration = this.GetRecoveryDuration();
            if (recoveryDuration > 0f && !this.context.WasCancelled)
            {
                this.context.Phase = AbilityPhase.Recovery;
                this.state = AbilityState.Recovery;
                this.stateTimeRemaining = recoveryDuration;
                for (var i = 0; i < this.recoveries.Count; i++)
                {
                    this.recoveries[i].OnEnter(this.context);
                }

                return;
            }

            this.EndCast(this.context.WasCancelled);
        }

        private void CancelWindup(string reason)
        {
            this.context.WasCancelled = true;
            this.context.CancelReason = reason;
            for (var i = 0; i < this.windups.Count; i++)
            {
                this.windups[i].OnExit(this.context);
            }

            this.EndCast(cancelled: true);
        }

        private void ExitWindup()
        {
            for (var i = 0; i < this.windups.Count; i++)
            {
                this.windups[i].OnExit(this.context);
            }
        }

        private void ExitRecovery()
        {
            for (var i = 0; i < this.recoveries.Count; i++)
            {
                this.recoveries[i].OnExit(this.context);
            }
        }

        private void EndCast(bool cancelled)
        {
            this.context.Phase = AbilityPhase.Ending;
            for (var i = 0; i < this.ends.Count; i++)
            {
                this.ends[i].OnEnd(this.context, cancelled);
            }

            this.state = AbilityState.Idle;
            this.stateTimeRemaining = 0f;
            this.context.Phase = AbilityPhase.Idle;
        }

        private GameObject ResolveCastOwner()
        {
            if (this.OwnerOverride != null)
            {
                return this.OwnerOverride;
            }

            if (this.caster != null)
            {
                return this.caster.gameObject;
            }

            return this.transform.root.gameObject;
        }

        private float GetWindupDuration()
        {
            var max = 0f;
            for (var i = 0; i < this.windups.Count; i++)
            {
                max = Mathf.Max(max, this.windups[i].Duration);
            }

            return max;
        }

        private float GetRecoveryDuration()
        {
            var max = 0f;
            for (var i = 0; i < this.recoveries.Count; i++)
            {
                max = Mathf.Max(max, this.recoveries[i].Duration);
            }

            return max;
        }

        private bool PassesConditions(bool reportDenial)
        {
            this.EnsureWired();
            this.context.ResetForCast(this, this.caster, this.ResolveCastOwner());
            this.context.Phase = AbilityPhase.CheckingConditions;
            for (var i = 0; i < this.conditions.Count; i++)
            {
                if (!this.conditions[i].Evaluate(this.context))
                {
                    if (reportDenial)
                    {
                        this.ReportDenial(this.conditions[i]);
                    }

                    return false;
                }
            }

            return true;
        }

        private void ReportDenial(IAbilityCondition condition)
        {
            if (condition is IAbilityDenialReporter reporter)
            {
                reporter.ReportDenied(this.context);
            }
        }

        private void OnTriggered()
        {
            this.TryActivate();
        }

        private void OnStopped()
        {
            this.RequestStop();
        }

        private void SubscribeTrigger()
        {
            if (this.subscribed || this.trigger == null)
            {
                return;
            }

            this.trigger.Triggered += this.OnTriggered;
            this.trigger.Stopped += this.OnStopped;
            this.subscribed = true;
        }

        private void UnsubscribeTrigger()
        {
            if (!this.subscribed || this.trigger == null)
            {
                return;
            }

            this.trigger.Triggered -= this.OnTriggered;
            this.trigger.Stopped -= this.OnStopped;
            this.subscribed = false;
        }

        private void EnsureWired()
        {
            if (this.cachesBuilt)
            {
                return;
            }

            this.AutoBindFromSiblings();
        }

        private void RebuildCaches()
        {
            this.UnsubscribeTrigger();

            this.conditions.Clear();
            this.costs.Clear();
            this.windups.Clear();
            this.aims.Clear();
            this.resolvers.Clear();
            this.effects.Clear();
            this.recoveries.Clear();
            this.ends.Clear();
            this.channelTickCosts.Clear();
            this.channelTickConditions.Clear();
            this.tickables.Clear();
            this.CooldownCost = null;
            this.ChargeCost = null;
            this.ManaCost = null;
            this.HealthCost = null;
            this.delivery = null;

            Collect(this.conditionComponents, this.conditions);
            Collect(this.costComponents, this.costs);
            Collect(this.windupComponents, this.windups);
            Collect(this.aimComponents, this.aims);
            Collect(this.resolverComponents, this.resolvers);
            Collect(this.effectComponents, this.effects);
            Collect(this.recoveryComponents, this.recoveries);
            Collect(this.endComponents, this.ends);
            Collect(this.channelTickCostComponents, this.channelTickCosts);
            Collect(this.channelTickConditionComponents, this.channelTickConditions);

            if (this.deliveryComponent is IAbilityDelivery d)
            {
                this.delivery = d;
            }

            if (this.trigger == null)
            {
                this.trigger = this.GetComponent<AbilityTrigger>();
            }

            for (var i = 0; i < this.costs.Count; i++)
            {
                if (this.costs[i] is CooldownCost cooldown)
                {
                    this.CooldownCost = cooldown;
                }

                if (this.costs[i] is ChargeCost charge)
                {
                    this.ChargeCost = charge;
                }

                if (this.costs[i] is ManaCost mana)
                {
                    this.ManaCost = mana;
                }

                if (this.costs[i] is HealthCost health)
                {
                    this.HealthCost = health;
                }
            }

            CollectTickables(this.trigger);
            CollectTickables(this.conditionComponents);
            CollectTickables(this.costComponents);
            CollectTickables(this.windupComponents);
            CollectTickables(this.aimComponents);
            CollectTickables(this.resolverComponents);
            CollectTickables(this.deliveryComponent);
            CollectTickables(this.effectComponents);
            CollectTickables(this.recoveryComponents);
            CollectTickables(this.endComponents);
            CollectTickables(this.channelTickCostComponents);
            CollectTickables(this.channelTickConditionComponents);

            this.cachesBuilt = true;
            this.SubscribeTrigger();
        }

        private void CollectTickables(MonoBehaviour behaviour)
        {
            if (behaviour is IAbilityTickable tickable && !this.tickables.Contains(tickable))
            {
                this.tickables.Add(tickable);
            }
        }

        private void CollectTickables(MonoBehaviour[] behaviours)
        {
            if (behaviours == null)
            {
                return;
            }

            for (var i = 0; i < behaviours.Length; i++)
            {
                this.CollectTickables(behaviours[i]);
            }
        }

        private static void Collect<T>(MonoBehaviour[] source, List<T> destination)
            where T : class
        {
            if (source == null)
            {
                return;
            }

            for (var i = 0; i < source.Length; i++)
            {
                if (source[i] is T typed)
                {
                    destination.Add(typed);
                }
            }
        }

        private static MonoBehaviour[] FillIfEmpty(MonoBehaviour[] current, MonoBehaviour[] all, System.Type interfaceType)
        {
            if (current != null && current.Length > 0)
            {
                return current;
            }

            var buffer = new List<MonoBehaviour>();
            for (var i = 0; i < all.Length; i++)
            {
                var behaviour = all[i];
                if (behaviour != null && interfaceType.IsInstanceOfType(behaviour))
                {
                    buffer.Add(behaviour);
                }
            }

            return buffer.ToArray();
        }

        private static MonoBehaviour[] ReplaceCostComponent(
            MonoBehaviour[] source,
            MonoBehaviour remove,
            MonoBehaviour add)
        {
            var buffer = new List<MonoBehaviour>();
            var added = false;

            if (source != null)
            {
                for (var i = 0; i < source.Length; i++)
                {
                    var behaviour = source[i];
                    if (behaviour == null || behaviour == remove || behaviour is ManaCost)
                    {
                        continue;
                    }

                    if (behaviour == add)
                    {
                        added = true;
                    }

                    buffer.Add(behaviour);
                }
            }

            if (!added && add != null)
            {
                buffer.Add(add);
            }

            return buffer.ToArray();
        }

        private static MonoBehaviour[] SwapBehaviour(
            MonoBehaviour[] source,
            MonoBehaviour remove,
            MonoBehaviour add)
        {
            var buffer = new List<MonoBehaviour>();
            var added = false;

            if (source != null)
            {
                for (var i = 0; i < source.Length; i++)
                {
                    var behaviour = source[i];
                    if (behaviour == null || behaviour == remove)
                    {
                        continue;
                    }

                    if (behaviour == add)
                    {
                        added = true;
                    }

                    buffer.Add(behaviour);
                }
            }

            if (!added && add != null)
            {
                buffer.Add(add);
            }

            return buffer.ToArray();
        }
    }
}

