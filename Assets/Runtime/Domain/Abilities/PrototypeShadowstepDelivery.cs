using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Shadowstep: first cast vanishes, second cast marks, blinks behind,
    /// and swings the equipped weapon. Losing invisibility returns the ability to the first stage.
    /// </summary>
    public sealed class PrototypeShadowstepDelivery : MonoBehaviour, IAbilityDelivery
    {
        public const int VeilStage = 1;
        public const int StrikeStage = 2;

        [SerializeField]
        [Tooltip("Viewport padding so enemies just off the screen edge can still be marked.")]
        private float screenEdgeMargin = 0.12f;

        [SerializeField]
        private float behindOffset = 1.25f;

        private const float PaidMana = 75f;
        private const float VeilCooldown = 8f;

        private int stage = VeilStage;
        private bool striking;
        private bool subscribed;
        private IHasHealth target;
        private AbilityContext context;
        private Action onComplete;
        private GameObject marker;
        private CharacterMovementController movement;
        private Ability ability;
        private ISignalBus signalBus;
        private IHasHealth ownerHealth;

        public int Stage => this.stage;

        private void OnEnable()
        {
            this.ability = this.GetComponent<Ability>();
            this.ApplyStageCosts();
            PrototypeAbilityRuntime.ShadowstepStage = this.stage;
        }

        private void OnDisable()
        {
            this.UnsubscribeDamage();
            this.ClearMarker();
            this.striking = false;
            this.stage = VeilStage;
            PrototypeAbilityRuntime.ShadowstepStage = VeilStage;
        }

        private void Update()
        {
            this.ApplyStageCosts();
            if (this.stage != StrikeStage || this.striking)
            {
                return;
            }

            if (!PrototypeAbilityRuntime.HidesPlayerFromEnemies)
            {
                this.RevertToVeil("invisibility lost");
                return;
            }

            PrototypeAbilityRuntime.SetPhase("shadowstep-veil", "cloaked — cast again to strike");
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.onComplete = onComplete;
            this.ability = this.GetComponent<Ability>() ?? this.ability;
            var owner = context?.Owner;
            if (owner == null)
            {
                onComplete?.Invoke();
                return;
            }

            if (this.stage == StrikeStage && PrototypeAbilityRuntime.HidesPlayerFromEnemies)
            {
                this.BeginStrike(owner);
                return;
            }

            this.EnterVeil(owner);
            onComplete?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.striking)
            {
                return;
            }

            this.context = context ?? this.context;
            this.onComplete = onComplete ?? this.onComplete;
            this.FinishStrike();
        }

        public void Stop(AbilityContext context)
        {
            if (this.striking)
            {
                this.ClearMarker();
                this.striking = false;
                this.target = null;
            }

            var complete = this.onComplete;
            this.onComplete = null;
            complete?.Invoke();
        }

        private void EnterVeil(GameObject owner)
        {
            this.stage = StrikeStage;
            PrototypeAbilityRuntime.ShadowstepStage = StrikeStage;
            PrototypeAbilityRuntime.SetStealth(owner, true);
            this.BindOwner(owner);
            this.SubscribeDamage();
            this.ApplyStageCosts();
            this.ability?.CooldownCost?.ResetCooldown();
            PrototypeAbilityRuntime.SetPhase("shadowstep-veil", "cloaked — cast again to strike");
        }

        private void BeginStrike(GameObject owner)
        {
            this.target = PrototypeAbilityWorld.FindNearestOnScreenInFacing(owner, this.screenEdgeMargin);
            if (this.target == null)
            {
                this.ability?.CooldownCost?.ResetCooldown();
                this.ApplyStageCosts();
                PrototypeAbilityRuntime.SetPhase("shadowstep-miss", "no enemy in facing on screen");
                this.onComplete?.Invoke();
                return;
            }

            this.movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            var body = this.target as Component;
            this.marker = PrototypeAbilityWorld.MakeMarker(
                "PROTOTYPE Shadowstep Mark",
                body.transform.position + Vector3.up * 2.3f,
                new Vector3(0.35f, 0.35f, 0.35f),
                new Color(0.55f, 0.25f, 0.9f, 0.95f));
            this.Blink(owner, body);
            this.striking = true;
            PrototypeAbilityRuntime.SetPhase("shadowstep-blink", $"behind {body.name}");
        }

        private void FinishStrike()
        {
            var owner = this.context?.Owner;
            PrototypeAbilityRuntime.PerformWeaponAttack(owner);
            PrototypeAbilityRuntime.SetStealth(owner, false);
            this.UnsubscribeDamage();
            this.ClearMarker();
            this.striking = false;
            this.target = null;
            this.stage = VeilStage;
            PrototypeAbilityRuntime.ShadowstepStage = VeilStage;
            this.ApplyStageCosts();
            PrototypeAbilityRuntime.SetPhase("shadowstep-strike", "blink and weapon attack");
            var complete = this.onComplete;
            this.context = null;
            this.onComplete = null;
            complete?.Invoke();
        }

        private void Blink(GameObject owner, Component body)
        {
            var enemyFacing = 1;
            var movementController = body.GetComponent<CharacterMovementController>()
                ?? body.GetComponentInParent<CharacterMovementController>();
            if (movementController != null)
            {
                enemyFacing = movementController.FacingSign >= 0 ? 1 : -1;
            }

            var behind = body.transform.position + new Vector3(-enemyFacing * this.behindOffset, 0f, 0f);
            behind.y = owner.transform.position.y;
            behind.z = owner.transform.position.z;
            this.movement?.Motor?.SetPosition(behind);
            this.movement?.QueueTeleport(behind);
        }

        private void BreakStealth(string reason)
        {
            var owner = this.context?.Owner
                ?? this.GetComponentInParent<AbilityCasterModule>()?.gameObject;
            if (owner != null)
            {
                PrototypeAbilityRuntime.SetStealth(owner, false);
            }

            this.RevertToVeil(reason);
        }

        private void RevertToVeil(string reason)
        {
            this.UnsubscribeDamage();
            this.ClearMarker();
            this.striking = false;
            this.target = null;
            this.stage = VeilStage;
            PrototypeAbilityRuntime.ShadowstepStage = VeilStage;
            this.ApplyStageCosts();
            this.ability?.CooldownCost?.TryBeginCooldown();
            PrototypeAbilityRuntime.SetPhase("shadowstep-ready", reason + " — stage 1");
        }

        private void ApplyStageCosts()
        {
            this.ability = this.ability != null ? this.ability : this.GetComponent<Ability>();
            if (this.ability == null)
            {
                return;
            }

            if (this.ability.ManaCost != null)
            {
                this.ability.ManaCost.Amount = this.stage == StrikeStage ? 0f : PaidMana;
            }

            this.ability.CooldownCost?.SetDuration(VeilCooldown);
        }

        private void BindOwner(GameObject owner)
        {
            var caster = owner.GetComponent<AbilityCasterModule>()
                ?? owner.GetComponentInParent<AbilityCasterModule>();
            this.signalBus = caster != null ? caster.SignalBus : null;
            this.ownerHealth = PrototypeAbilityWorld.FindPlayerHealth(owner);
        }

        private void SubscribeDamage()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = true;
        }

        private void UnsubscribeDamage()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                this.subscribed = false;
                return;
            }

            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = false;
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.stage != StrikeStage || this.striking || signal.Amount <= 0f)
            {
                return;
            }

            var targetBody = signal.Target as Component;
            var ownerBody = this.ownerHealth as Component;
            if (targetBody == null || ownerBody == null)
            {
                return;
            }

            if (targetBody.transform.root != ownerBody.transform.root)
            {
                return;
            }

            this.BreakStealth("took damage");
        }

        private void ClearMarker()
        {
            if (this.marker == null)
            {
                return;
            }

            Destroy(this.marker);
            this.marker = null;
        }
    }
}
