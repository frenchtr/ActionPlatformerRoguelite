using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Sim driver for the weapon cast. The prefab owns the pipeline and which attack
    /// gesture the button uses. This module owns facing lock, loadout numbers, and the damage source.
    /// </summary>
    public sealed class WeaponModule : CharacterModule, IWeaponLoadout, IEquippedWeapon, IBowScalars, IDamageSource, IAbilityFacing, IAbilitySuppression
    {
        public const float MinimumRecoveryDuration = 0.05f;

        public const float DefaultHeavyHoldSeconds = 0.18f;

        public const float MinimumWindupDuration = 0.05f;

        [SerializeField]
        private Ability ability;

        [SerializeField]
        private Transform weaponsRoot;

        [SerializeField]
        private float damage = 14f;

        [SerializeField]
        private float riposteDamageMultiplier = RiposteDamage.DefaultMultiplier;

        [SerializeField]
        private float heavyHoldSeconds = DefaultHeavyHoldSeconds;

        private PlayerStatGraphBehaviour playerStats;
        private IStat damageStat;
        private bool isEvolved;
        private bool baselinesCaptured;
        private float baselineDamage;
        private float baselineRiposte;
        private float baselineWindupDuration;
        private float baselineActiveDuration;
        private float baselineRecoveryDuration;
        private Vector3 baselineHitboxSize;
        private float baselineForwardOffset;
        private float baselineImpactShake;
        private int swingFacingSign = 1;
        private string equippedWeaponId = string.Empty;
        private ActiveWindowDelivery window;
        private TimedWindup windup;
        private TimedRecovery recovery;
        private ForwardBoxResolver resolver;
        private SwingDamageEffect damageEffect;
        private SwingFeedback feedback;
        private ImpactShakeEffect impactShake;
        private HeavySwing heavySwing;
        private bool attackPending;
        private float attackHeldSeconds;
        private bool heavyCast;
        private float restoreWindup;
        private float restoreActive;
        private float restoreRecovery;
        private Vector3 restoreHitbox;
        private float restoreForward;
        private float restoreShake;
        private readonly List<HeldPropLoadout> presentations = new();
        private ChargeOnHoldTrigger charge;
        private BowShot bowShot;
        private BowDrawFeedback drawFeedback;
        private BowPresentation bowPresentation;
        private BowFeedbackAudio bowAudio;
        private BowDrawManeuver drawManeuver;
        private MoveModule move;
        private JumpModule jump;
        private DashModule dash;
        private BackstepModule backstep;
        private StatModifier drawMoveModifier;
        private static readonly PriorityModifierGroup DrawMoveGroup = new(1000);
        private bool attackHeld;
        private bool blockHeld;
        private bool drawQueued;
        private bool drawStartedThisFrame;
        private bool raiseStartedThisFrame;
        private bool raiseResumePending;
        private bool bufferedAttack;
        private bool bowEquipped;
        private bool slashApproach;
        private float baselineMaxDraw = 0.75f;
        private float baselineMinDamageFraction = 0.35f;
        private float baselineMinSpeed = 16f;
        private float baselineMaxSpeed = 48f;
        private float baselineLifetime = 0.6f;
        private Vector3 baselineArrowSize = new(0.4f, 0.4f, 0.6f);

        public override int Priority => 30;

        public IStat Damage
        {
            get
            {
                this.EnsureStat();
                return this.damageStat;
            }
        }

        public bool IsEvolved => this.isEvolved;

        public string Id => this.equippedWeaponId ?? string.Empty;

        public bool IsAttacking => this.ability != null && this.ability.State == AbilityState.Firing;

        public bool IsDrawing => this.charge != null && this.charge.IsHolding;

        /// <summary>Block is holding the bow up. The pull plays here, before the attack draws.</summary>
        public bool IsBowRaised { get; private set; }

        public float DrawCharge => this.charge != null ? this.charge.ChargeLevel : 0f;

        public float DrawSecondsRemaining => this.charge == null
            ? 0f
            : Mathf.Max(0f, this.charge.MaxChargeSeconds * (1f - this.charge.ChargeLevel));

        public float MaxDrawSeconds => this.charge != null ? this.charge.MaxChargeSeconds : 0f;

        public int BowPoseVersion { get; private set; }

        public bool BowPoseIsLoose { get; private set; }

        public bool BowPoseSkipsPull { get; private set; }

        /// <summary>An arrow is on the string. The next raise skips pulling another one.</summary>
        public bool ArrowLoaded { get; private set; }

        public float DrawPoseElapsed { get; private set; }

        /// <summary>Time spent pulling an arrow while the bow is raised and not yet drawing.</summary>
        public float RaisePoseElapsed { get; private set; }

        public bool UsesBow => this.bowEquipped;

        public AnimationClip RangedAttackClip => this.bowPresentation != null ? this.bowPresentation.LooseClip : null;

        public AnimationClip BowRaiseClip => this.bowPresentation != null ? this.bowPresentation.RaiseClip : null;

        public AnimationClip BowDrawClip => this.bowPresentation != null ? this.bowPresentation.DrawClip : null;

        public AnimationClip BowLooseClip => this.bowPresentation != null ? this.bowPresentation.LooseClip : null;

        public AnimationClip RangedMoveClip => this.bowPresentation != null ? this.bowPresentation.MoveClip : null;

        public int FacingSign { get; private set; } = 1;

        public bool IsSuppressed { get; private set; }

        public float RiposteDamageMultiplier => this.riposteDamageMultiplier;

        public Ability ActiveAbility => this.ability;

        /// <summary>
        /// Seconds until the hit pose, then the follow-through after it.
        /// The hit pose arrives as the active window closes.
        /// </summary>
        public bool TryCopySwingTiming(out float secondsUntilImpact, out float followThrough)
        {
            this.ResolveRefs();
            if (this.ability == null || this.ability.State == AbilityState.Idle)
            {
                secondsUntilImpact = 0f;
                followThrough = 0f;
                return false;
            }

            WeaponSwingClock.Copy(
                this.ability.State,
                this.ability.PhaseTimeRemaining,
                this.window != null ? this.window.Remaining : 0f,
                this.window != null ? this.window.Duration : 0f,
                out secondsUntilImpact,
                out followThrough);
            return true;
        }

        private void Awake()
        {
            this.ResolveRefs();
            this.EnsureStat();
            this.CaptureBaselines();
        }

        private void OnDestroy()
        {
            this.ClearDrawManeuver();
            if (this.damageStat != null)
            {
                this.damageStat.Changed -= this.OnDamageChanged;
            }
        }

        public void AddDamageBonus(float amount)
        {
            this.EnsureStat();
            var attackPower = this.AttackPowerStat();
            if (attackPower == null || amount <= 0f)
            {
                return;
            }

            attackPower.Base += amount;
        }

        public void Evolve(float damageBonus)
        {
            this.isEvolved = true;
        }

        public void AddRecoveryDuration(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.ResolveRefs();
            if (this.recovery == null)
            {
                return;
            }

            this.recovery.SetDuration(Mathf.Max(MinimumRecoveryDuration, this.recovery.Duration + amount));
        }

        public void ReduceRecoveryDuration(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.recovery == null)
            {
                return;
            }

            this.recovery.SetDuration(Mathf.Max(MinimumRecoveryDuration, this.recovery.Duration - amount));
        }

        public void ReduceWindupDuration(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.charge != null)
            {
                this.charge.SetMaxChargeSeconds(
                    Mathf.Max(MinimumWindupDuration, this.charge.MaxChargeSeconds - amount));
                return;
            }

            if (this.windup == null)
            {
                return;
            }

            this.windup.SetDuration(Mathf.Max(MinimumWindupDuration, this.windup.Duration - amount));
        }

        public void AddActiveDuration(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            // A bow's charge time is the draw. Lengthening it makes the bow slower,
            // so Sweep is a no-op while a bow is equipped.
            if (this.UsesBow)
            {
                return;
            }

            if (this.window != null)
            {
                this.window.SetDuration(Mathf.Max(0f, this.window.Duration + amount));
            }
        }

        public void AddHitboxSize(float additive)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.resolver != null)
            {
                this.resolver.AddHitboxSize(additive);
                return;
            }

            this.bowShot?.AddHitboxSize(additive);
        }

        public void AddForwardReach(float amount)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.resolver != null)
            {
                this.resolver.AddForwardReach(amount);
                return;
            }

            this.bowShot?.AddSpeed(amount);
        }

        public void AddArrowLifetime(float amount)
        {
            this.ResolveRefs();
            if (!this.UsesBow)
            {
                return;
            }

            this.bowShot?.AddLifetime(amount);
        }

        public void AddTapDamageFraction(float amount)
        {
            this.ResolveRefs();
            if (!this.UsesBow)
            {
                return;
            }

            this.bowShot?.AddTapFraction(amount);
        }

        public void AddRiposteMultiplier(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            this.riposteDamageMultiplier = Mathf.Max(0f, this.riposteDamageMultiplier + amount);
            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.riposteDamageMultiplier;
            }
        }

        /// <summary>
        /// Starts the equipped weapon's attack for a Grapple arrival. The next connecting
        /// swing deals <paramref name="damageMultiplier"/> times damage and stuns for
        /// <paramref name="stunDuration"/> seconds. Returns false when no melee swing can start.
        /// </summary>
        public bool TryPerformGrappleStrike(
            float damageMultiplier,
            float stunDuration,
            ConditionTemplate stunned)
        {
            this.ResolveRefs();
            if (this.ability == null || this.ability.State != AbilityState.Idle)
            {
                return false;
            }

            var trigger = this.ability.Trigger;
            if (trigger == null || this.damageEffect == null)
            {
                return false;
            }

            this.damageEffect.ArmGrappleStrike(damageMultiplier, stunDuration, stunned);
            trigger.Pull();
            if (this.ability.State == AbilityState.Idle && this.damageEffect.GrappleStrikeArmed)
            {
                this.damageEffect.ClearGrappleStrike();
                return false;
            }

            return true;
        }

        public void ClearPendingGrappleStrike()
        {
            this.ResolveRefs();
            this.damageEffect?.ClearGrappleStrike();
        }

        /// <summary>
        /// Destroys the current weapon under <see cref="weaponsRoot"/> and instances <paramref name="prefab"/>.
        /// Swing baselines and defense tuning are captured from that instance.
        /// A <see cref="HeldPropLoadout"/> on the prefab replaces the meshes in the knight's slots.
        /// </summary>
        public void Equip(GameObject prefab)
        {
            this.equippedWeaponId = string.Empty;
            this.TryEquipPrefab(prefab);
        }

        public void Equip(StartingWeaponDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            this.equippedWeaponId = string.Empty;
            if (!this.TryEquipPrefab(definition.Prefab))
            {
                return;
            }

            this.equippedWeaponId = definition.Id;
        }

        private bool TryEquipPrefab(GameObject prefab)
        {
            if (prefab == null)
            {
                return false;
            }

            this.attackPending = false;
            this.attackHeldSeconds = 0f;
            this.heavyCast = false;
            this.attackHeld = false;
            this.bufferedAttack = false;
            var parent = this.ResolveWeaponsRoot();
            this.RestorePresentation();
            this.ClearWeaponChildren(parent);

            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = prefab.name;
            var equipped = instance.GetComponent<Ability>()
                ?? instance.GetComponentInChildren<Ability>(true);
            if (equipped == null)
            {
                DestroyObject(instance);
                return false;
            }

            equipped.AutoBindFromSiblings();
            equipped.OwnerOverride = instance;
            this.ability = equipped;
            this.isEvolved = false;
            this.baselinesCaptured = false;
            this.ResolveRefs();
            this.EnsureStat();
            this.CaptureBaselines();
            this.SetAttackPowerBase(this.baselineDamage);

            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.baselineRiposte;
            }

            this.ApplyDefense(instance);
            this.bowEquipped = this.charge != null;
            this.IsBowRaised = false;
            this.ArrowLoaded = false;
            this.drawQueued = false;
            this.raiseResumePending = false;
            this.ShowPresentation(instance);
            return true;
        }

        public void Reset()
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.attackPending = false;
            this.attackHeldSeconds = 0f;
            this.heavyCast = false;
            this.bufferedAttack = false;
            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = 0f;
            }

            this.isEvolved = false;
            this.EnsureStat();
            var attackPower = this.AttackPowerStat();
            if (attackPower != null)
            {
                attackPower.ClearModifiers();
                this.SetAttackPowerBase(this.baselineDamage);
            }
            this.riposteDamageMultiplier = this.baselineRiposte;
            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.riposteDamageMultiplier;
            }

            if (this.bowEquipped)
            {
                this.charge?.SetMaxChargeSeconds(this.baselineMaxDraw);
                this.recovery?.SetDuration(this.baselineRecoveryDuration);
                if (this.bowShot != null)
                {
                    this.bowShot.MinDamageFraction = this.baselineMinDamageFraction;
                    this.bowShot.MinSpeed = this.baselineMinSpeed;
                    this.bowShot.MaxSpeed = this.baselineMaxSpeed;
                    this.bowShot.Lifetime = this.baselineLifetime;
                    this.bowShot.HitboxSize = this.baselineArrowSize;
                }

                if (this.impactShake != null)
                {
                    this.impactShake.Force = this.baselineImpactShake;
                }

                return;
            }

            this.windup?.SetDuration(this.baselineWindupDuration);
            this.window?.SetDuration(this.baselineActiveDuration);
            this.recovery?.SetDuration(this.baselineRecoveryDuration);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = this.baselineHitboxSize;
                this.resolver.ForwardOffset = this.baselineForwardOffset;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = this.baselineImpactShake;
            }
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.ResolveRefs();
            this.EnsureStat();
            var incoming = context.FacingSign < 0 ? -1 : 1;
            this.FacingSign = incoming;
            this.IsSuppressed = context.SuppressAttack;

            var wasFiring = this.IsAttacking;
            this.drawStartedThisFrame = false;
            this.raiseStartedThisFrame = false;
            if (this.ApplyCastCancel(context))
            {
                var stripped = context.Command;
                stripped.AttackDown = false;
                context.Command = stripped;
            }

            if (this.heavyCast && !this.IsCastBusy)
            {
                this.RestoreLightSwing();
            }

            this.RememberAttackPress(context);
            this.ArmBufferedPress(context);
            this.DriveWeaponAttack(context);
            if (this.charge != null)
            {
                this.charge.ChargeAdvances = this.charge.IsHolding
                    && this.IsBowRaised
                    && context.Command.AttackHeld;
            }

            // Windup weapons enter the hit inside Tick. Capture facing after that,
            // or a left-facing swing locks to the default right sign.
            this.ability?.Tick(context.DeltaTime);
            this.AdvanceBowPose(context.DeltaTime);
            this.TryStartQueuedDraw();

            if (this.heavyCast && (this.ability == null || this.ability.State == AbilityState.Idle))
            {
                this.RestoreLightSwing();
            }

            if (this.ArmBufferedPress(context))
            {
                this.DriveWeaponAttack(context);
            }

            var firing = this.IsAttacking;
            if (!wasFiring && firing)
            {
                this.swingFacingSign = incoming;
                this.feedback?.Begin(this.gameObject);
            }

            if (firing)
            {
                context.LockFacing = true;
                context.FacingSign = this.swingFacingSign;
                this.FacingSign = this.swingFacingSign;
            }
            else if (wasFiring)
            {
                this.feedback?.End();
            }

            this.PresentSwordSlash(this.ability != null ? this.ability.State : AbilityState.Idle);

            this.drawFeedback?.Present(this.FacingSign, context.DeltaTime);
            this.ApplyDrawManeuver();
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (!this.IsBowRaised && !this.IsDrawing)
            {
                return;
            }

            if (!this.EvasionInProgress())
            {
                return;
            }

            this.LowerBow();
            this.blockHeld = context.Command.BlockHeld;
            this.attackHeld = context.Command.AttackHeld;
            this.ApplyDrawManeuver();
        }

        private bool IsCastBusy => this.ability != null && this.ability.State != AbilityState.Idle;

        /// <summary>
        /// Ends the cast requested by a defensive verb before this step ticks the ability.
        /// A same-frame Attack press is consumed so the cancel does not start a new swing.
        /// </summary>
        private bool ApplyCastCancel(CharacterSimulationContext context)
        {
            if (context.CancelWeaponCast == WeaponCastCancel.None)
            {
                return false;
            }

            var ended = false;
            if (this.charge != null && this.charge.IsHolding)
            {
                this.charge.Cancel();
                ended = true;
            }

            if (this.ability != null && this.ability.Cancel(context.CancelWeaponCast == WeaponCastCancel.All))
            {
                ended = true;
            }

            return ended && context.Command.AttackDown;
        }

        private void RememberAttackPress(CharacterSimulationContext context)
        {
            if (context.SuppressAttack || context.Command.AttackCancelled)
            {
                this.bufferedAttack = false;
                return;
            }

            if (context.Command.AttackDown && this.IsCastBusy)
            {
                this.bufferedAttack = true;
            }
        }

        /// <summary>
        /// One remembered Attack press becomes a press on the first idle frame after dash and backstep.
        /// </summary>
        private bool ArmBufferedPress(CharacterSimulationContext context)
        {
            if (!this.bufferedAttack
                || this.IsCastBusy
                || context.SuppressAttack
                || this.HoldBufferedAttack(context)
                || (this.charge != null && this.charge.IsHolding))
            {
                return false;
            }

            this.bufferedAttack = false;
            var command = context.Command;
            command.AttackDown = true;
            context.Command = command;
            return true;
        }

        private bool HoldBufferedAttack(CharacterSimulationContext context)
        {
            if (context.CancelWeaponCast == WeaponCastCancel.All)
            {
                return true;
            }

            var dash = this.GetComponent<DashModule>();
            if (dash != null && dash.isActiveAndEnabled && dash.IsDashing)
            {
                return true;
            }

            var backstep = this.GetComponent<BackstepModule>();
            return backstep != null && backstep.isActiveAndEnabled && backstep.IsBackstepping;
        }

        /// <summary>
        /// The equipped prefab decides the button. A bow raises on block and draws, charges, and looses on attack.
        /// A heavy swing taps for the light and holds for the heavy. Anything else fires on the press.
        /// </summary>
        private void DriveWeaponAttack(CharacterSimulationContext context)
        {
            if (this.charge != null)
            {
                this.attackPending = false;
                this.DriveAttack(context);
                return;
            }

            if (this.heavySwing != null)
            {
                this.ConsiderAttack(context);
                return;
            }

            this.attackPending = false;
            if (context.SuppressAttack
                || !context.Command.AttackDown
                || this.ability == null
                || this.ability.State != AbilityState.Idle
                || this.ability.Trigger == null)
            {
                return;
            }

            this.ability.Trigger.Pull();
        }

        private void DriveAttack(CharacterSimulationContext context)
        {
            var trigger = this.ability?.Trigger;
            if (trigger == null)
            {
                return;
            }

            if (context.Command.AttackCancelled || this.EvasionInProgress())
            {
                this.LowerBow();
                this.RememberBowButtons(context);
                return;
            }

            var chargeHold = trigger as ChargeOnHoldTrigger;
            var blockPressed = context.Command.BlockDown || (context.Command.BlockHeld && !this.blockHeld);
            var attackReleased = context.Command.AttackReleased
                || (this.attackHeld && !context.Command.AttackHeld);
            if (blockPressed)
            {
                this.StartRaise();
            }

            if (context.Command.AttackDown && this.IsBowRaised && !context.SuppressAttack)
            {
                if (this.CanStartDraw())
                {
                    this.StartDraw(trigger);
                }
                else
                {
                    this.drawQueued = true;
                }
            }

            var loosed = false;
            if (attackReleased && chargeHold != null && chargeHold.IsHolding)
            {
                this.Loose(trigger, context.Command.BlockHeld);
                loosed = true;
            }
            else if (attackReleased)
            {
                this.drawQueued = false;
            }

            if (loosed && !context.Command.BlockHeld)
            {
                this.DropRaiseAfterShot();
            }
            else if (!loosed && this.IsBowRaised && !context.Command.BlockHeld)
            {
                this.LowerBow();
            }

            this.RememberBowButtons(context);
        }

        private void RememberBowButtons(CharacterSimulationContext context)
        {
            this.blockHeld = context.Command.BlockHeld;
            this.attackHeld = context.Command.AttackHeld;
        }

        private void TryStartQueuedDraw()
        {
            if (!this.drawQueued || !this.attackHeld || !this.IsBowRaised || this.IsSuppressed)
            {
                return;
            }

            if (!this.CanStartDraw())
            {
                return;
            }

            var trigger = this.ability.Trigger;
            if (trigger == null)
            {
                return;
            }

            this.StartDraw(trigger);
        }

        private bool CanStartDraw()
        {
            return this.IsBowRaised
                && this.ArrowLoaded
                && this.ability != null
                && this.ability.State == AbilityState.Idle
                && !this.IsDrawing;
        }

        private void StartRaise()
        {
            if (this.IsBowRaised)
            {
                return;
            }

            this.IsBowRaised = true;
            this.RaisePoseElapsed = this.ArrowLoaded ? this.PullPoseSeconds : 0f;
            this.BowPoseSkipsPull = this.ArrowLoaded;
            this.DrawPoseElapsed = 0f;
            this.raiseStartedThisFrame = true;
            this.NoteBowPose(false);
            this.bowAudio?.PlayDraw();
        }

        private void StartDraw(AbilityTrigger trigger)
        {
            this.drawQueued = false;
            this.DrawPoseElapsed = 0f;
            this.BowPoseSkipsPull = true;
            trigger.Pull();
            this.drawStartedThisFrame = true;
            this.NoteBowPose(false);
        }

        private void Loose(AbilityTrigger trigger, bool keepRaised)
        {
            this.drawFeedback?.ReleaseImpulse(this.DrawCharge);
            trigger.Release();
            this.ArrowLoaded = false;
            this.DrawPoseElapsed = 0f;
            this.RaisePoseElapsed = 0f;
            this.drawQueued = false;
            this.BowPoseSkipsPull = false;
            this.NoteBowPose(true);
            this.raiseResumePending = keepRaised && this.IsBowRaised;
        }

        private void DropRaiseAfterShot()
        {
            this.IsBowRaised = false;
            this.drawQueued = false;
            this.raiseResumePending = false;
            this.RaisePoseElapsed = 0f;
        }

        private void AdvanceBowPose(float deltaTime)
        {
            var casting = this.ability != null && this.ability.State != AbilityState.Idle;
            if (this.raiseResumePending && !casting && this.IsBowRaised && !this.IsDrawing)
            {
                this.raiseResumePending = false;
                this.RaisePoseElapsed = 0f;
                this.BowPoseSkipsPull = false;
                this.raiseStartedThisFrame = true;
                this.NoteBowPose(false);
            }

            var delta = Mathf.Max(0f, deltaTime);
            if (this.IsBowRaised && !this.IsDrawing && !this.raiseStartedThisFrame && !casting)
            {
                this.RaisePoseElapsed += delta;
                if (this.RaisePoseElapsed >= this.PullPoseSeconds)
                {
                    this.RaisePoseElapsed = this.PullPoseSeconds;
                    this.ArrowLoaded = true;
                }
            }

            if (this.IsDrawing && !this.drawStartedThisFrame)
            {
                this.DrawPoseElapsed += delta;
            }
        }

        private float PullPoseSeconds =>
            Mathf.Max(0f, this.MaxDrawSeconds) * CharacterAnimationPose.BowPullShare;

        private void ConsiderAttack(CharacterSimulationContext context)
        {
            if (this.heavySwing == null || this.ability?.Trigger == null)
            {
                this.attackPending = false;
                return;
            }

            if (context.Command.AttackCancelled || context.SuppressAttack || this.ability.State != AbilityState.Idle)
            {
                this.attackPending = false;
                return;
            }

            var command = context.Command;
            if (command.AttackDown && !command.AttackHeld)
            {
                this.attackPending = false;
                this.BeginLight();
                return;
            }

            if (command.AttackDown && command.AttackHeld)
            {
                this.attackPending = true;
                this.attackHeldSeconds = 0f;
            }

            if (!this.attackPending)
            {
                return;
            }

            if (command.AttackReleased)
            {
                this.attackPending = false;
                this.BeginLight();
                return;
            }

            if (!command.AttackHeld)
            {
                this.attackPending = false;
                return;
            }

            this.attackHeldSeconds += Mathf.Max(0f, context.DeltaTime);
            if (this.attackHeldSeconds >= this.heavyHoldSeconds)
            {
                this.attackPending = false;
                this.BeginHeavy();
            }
        }

        private void BeginLight()
        {
            this.ability.Trigger.Pull();
        }

        private void BeginHeavy()
        {
            if (this.heavySwing == null)
            {
                this.BeginLight();
                return;
            }

            this.CaptureBaselines();
            this.restoreWindup = this.windup != null ? this.windup.Duration : 0f;
            this.restoreActive = this.window != null ? this.window.Duration : 0f;
            this.restoreRecovery = this.recovery != null ? this.recovery.Duration : 0f;
            this.restoreHitbox = this.resolver != null ? this.resolver.HitboxSize : Vector3.zero;
            this.restoreForward = this.resolver != null ? this.resolver.ForwardOffset : 0f;
            this.restoreShake = this.impactShake != null ? this.impactShake.Force : 0f;
            this.heavyCast = true;

            this.windup?.SetDuration(this.heavySwing.WindupDuration + (this.restoreWindup - this.baselineWindupDuration));
            this.window?.SetDuration(this.heavySwing.ActiveDuration + (this.restoreActive - this.baselineActiveDuration));
            this.recovery?.SetDuration(Mathf.Max(
                MinimumRecoveryDuration,
                this.heavySwing.RecoveryDuration + (this.restoreRecovery - this.baselineRecoveryDuration)));

            if (this.resolver != null)
            {
                var size = this.heavySwing.HitboxSize + (this.restoreHitbox - this.baselineHitboxSize);
                size.x = Mathf.Max(0f, size.x);
                size.y = Mathf.Max(0f, size.y);
                size.z = Mathf.Max(0f, size.z);
                this.resolver.HitboxSize = size;
                this.resolver.ForwardOffset = this.heavySwing.ForwardOffset + (this.restoreForward - this.baselineForwardOffset);
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = Mathf.Max(
                    0f,
                    this.heavySwing.ImpactShake + (this.restoreShake - this.baselineImpactShake));
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = this.heavySwing.Damage - this.baselineDamage;
            }

            this.ability.Trigger.Pull();
            if (this.ability.State == AbilityState.Idle)
            {
                this.RestoreLightSwing();
            }
        }

        private void RestoreLightSwing()
        {
            if (!this.heavyCast)
            {
                return;
            }

            this.heavyCast = false;
            this.windup?.SetDuration(this.restoreWindup);
            this.window?.SetDuration(this.restoreActive);
            this.recovery?.SetDuration(this.restoreRecovery);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = this.restoreHitbox;
                this.resolver.ForwardOffset = this.restoreForward;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = this.restoreShake;
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = 0f;
            }
        }

        private void PresentSwordSlash(AbilityState state)
        {
            if (this.UsesBow)
            {
                this.ClearSlashApproach();
                return;
            }

            if (this.feedback == null || this.resolver == null)
            {
                return;
            }

            if (state == AbilityState.Windup || state == AbilityState.Firing)
            {
                var facing = state == AbilityState.Firing ? this.swingFacingSign : this.FacingSign;
                var volume = this.resolver.ResolveVolume(this.transform.position, facing);
                if (!this.slashApproach)
                {
                    if (!this.TryCopySwingTiming(out var untilImpact, out _))
                    {
                        return;
                    }

                    this.feedback.BeginSlash(volume.Center, facing, volume.Size, untilImpact);
                    this.slashApproach = true;
                    return;
                }

                this.feedback.MoveSlash(volume.Center, facing, volume.Size);
                return;
            }

            if (state == AbilityState.Recovery && this.slashApproach)
            {
                if (this.feedback.Connected)
                {
                    var volume = this.resolver.ResolveVolume(this.transform.position, this.swingFacingSign);
                    this.feedback.MoveSlash(volume.Center, this.swingFacingSign, volume.Size);
                    this.feedback.ImpactSlash(volume.Center, this.swingFacingSign);
                }
                else
                {
                    this.feedback.CancelSlash();
                }

                this.slashApproach = false;
                return;
            }

            this.ClearSlashApproach();
        }

        private void ClearSlashApproach()
        {
            if (!this.slashApproach)
            {
                return;
            }

            this.feedback?.CancelSlash();
            this.slashApproach = false;
        }

        private Transform ResolveWeaponsRoot()
        {
            if (this.weaponsRoot != null)
            {
                return this.weaponsRoot;
            }

            var found = this.transform.Find("Weapons");
            if (found != null)
            {
                this.weaponsRoot = found;
                return found;
            }

            var created = new GameObject("Weapons");
            created.transform.SetParent(this.transform, false);
            this.weaponsRoot = created.transform;
            return this.weaponsRoot;
        }

        private void RestorePresentation()
        {
            for (var i = 0; i < this.presentations.Count; i++)
            {
                this.presentations[i]?.Restore();
            }

            this.presentations.Clear();
        }

        private void ShowPresentation(GameObject instance)
        {
            var found = instance.GetComponents<HeldPropLoadout>();
            for (var i = 0; i < found.Length; i++)
            {
                found[i].Show(this.transform);
                this.presentations.Add(found[i]);
            }
        }

        private void ClearWeaponChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                DestroyObject(parent.GetChild(i).gameObject);
            }
        }

        private void ApplyDefense(GameObject weaponRoot)
        {
            var defense = weaponRoot.GetComponent<WeaponDefense>();
            if (defense == null)
            {
                return;
            }

            var parry = this.GetComponent<IParryTuning>();
            parry?.SetBaseline(defense.ParryRange);

            var block = this.GetComponent<IBlockTuning>();
            block?.SetBaseline(defense.ChipDamageFraction);
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        private void ResolveRefs()
        {
            if (this.ability == null)
            {
                this.ability = this.GetComponent<Ability>() ?? this.GetComponentInChildren<Ability>(true);
            }

            var host = this.ability != null ? this.ability.gameObject : this.gameObject;
            this.window = host.GetComponent<ActiveWindowDelivery>();
            this.windup = host.GetComponent<TimedWindup>();
            this.recovery = host.GetComponent<TimedRecovery>();
            this.resolver = host.GetComponent<ForwardBoxResolver>();
            this.damageEffect = host.GetComponent<SwingDamageEffect>();
            this.feedback = host.GetComponent<SwingFeedback>();
            this.impactShake = host.GetComponent<ImpactShakeEffect>();
            this.heavySwing = host.GetComponent<HeavySwing>();
            this.charge = host.GetComponent<ChargeOnHoldTrigger>();
            this.bowShot = host.GetComponent<BowShot>();
            this.drawFeedback = host.GetComponent<BowDrawFeedback>();
            this.bowPresentation = host.GetComponent<BowPresentation>();
            this.bowAudio = host.GetComponent<BowFeedbackAudio>();
            this.drawManeuver = host.GetComponent<BowDrawManeuver>();
            this.BindSwipeFeedback();
        }

        private void ResolveManeuverModules()
        {
            if (this.move == null)
            {
                this.move = this.GetComponent<MoveModule>();
            }

            if (this.jump == null)
            {
                this.jump = this.GetComponent<JumpModule>();
            }

            if (this.dash == null)
            {
                this.dash = this.GetComponent<DashModule>();
            }

            if (this.backstep == null)
            {
                this.backstep = this.GetComponent<BackstepModule>();
            }
        }

        private void ApplyDrawManeuver()
        {
            this.ResolveManeuverModules();
            if (!this.IsBowRaised || this.drawManeuver == null)
            {
                this.ClearDrawManeuver();
                return;
            }

            var moveScale = this.drawManeuver.MoveSpeedScale;
            var moveStat = this.move != null ? this.move.MoveSpeed : null;
            if (moveStat != null
                && (this.drawMoveModifier == null || !Mathf.Approximately(this.drawMoveModifier.Value, moveScale)))
            {
                moveStat.RemoveModifiersFromSource(this);
                this.drawMoveModifier = new StatModifier(
                    DrawMoveGroup,
                    ModifierStackingMode.Multiplicative,
                    moveScale,
                    this);
                moveStat.AddModifier(this.drawMoveModifier);
            }

            if (this.jump != null)
            {
                this.jump.HeightScale = this.drawManeuver.JumpHeightScale;
            }
        }

        private void ClearDrawManeuver()
        {
            if (this.move != null && this.move.MoveSpeed != null)
            {
                this.move.MoveSpeed.RemoveModifiersFromSource(this);
            }

            this.drawMoveModifier = null;
            if (this.jump != null)
            {
                this.jump.HeightScale = 1f;
            }
        }

        private void LowerBow()
        {
            this.charge?.Cancel();
            this.IsBowRaised = false;
            this.drawQueued = false;
            this.raiseResumePending = false;
            this.RaisePoseElapsed = 0f;
            this.DrawPoseElapsed = 0f;
        }

        private bool EvasionInProgress()
        {
            this.ResolveManeuverModules();
            var dashed = this.dash != null && this.dash.isActiveAndEnabled && this.dash.IsDashing;
            var steppedBack = this.backstep != null && this.backstep.isActiveAndEnabled && this.backstep.IsBackstepping;
            return dashed || steppedBack;
        }

        private void NoteBowPose(bool loose)
        {
            this.BowPoseVersion++;
            this.BowPoseIsLoose = loose;
            if (loose)
            {
                this.BowPoseSkipsPull = false;
            }
        }

        /// <summary>
        /// The swipe volume lives on the player. A freshly equipped weapon does not
        /// carry that reference, so an attack would play with no visible volume.
        /// </summary>
        private void BindSwipeFeedback()
        {
            if (this.feedback == null || this.feedback.SwipeFeedback != null)
            {
                return;
            }

            var swipe = this.GetComponent<AttackSwipeFeedback>()
                ?? this.GetComponentInChildren<AttackSwipeFeedback>(true);
            if (swipe != null)
            {
                this.feedback.SwipeFeedback = swipe;
            }
        }

        private void EnsureStat()
        {
            if (this.damageStat != null)
            {
                return;
            }

            this.playerStats = PlayerStatGraphBehaviour.ResolveOrAdd(this.gameObject);
            this.damageStat = this.playerStats != null ? this.playerStats.AttackPowerView : null;
            if (this.damageStat != null)
            {
                this.damageStat.Changed += this.OnDamageChanged;
            }

            var initial = this.damageEffect != null ? this.damageEffect.Damage : this.damage;
            this.SetAttackPowerBase(initial);
            if (this.damageEffect != null)
            {
                this.riposteDamageMultiplier = this.damageEffect.RiposteMultiplier;
            }
        }

        private Stat AttackPowerStat()
        {
            return this.playerStats != null ? this.playerStats.Graph.AttackPowerStat : null;
        }

        private void SetAttackPowerBase(float weaponBase)
        {
            if (this.playerStats == null)
            {
                return;
            }

            this.playerStats.SetAttackPowerBase(weaponBase);
        }

        private void OnDamageChanged()
        {
            if (this.damageEffect != null && this.damageStat != null)
            {
                this.damageEffect.Damage = this.damageStat.Value;
            }
        }

        private void CaptureBaselines()
        {
            if (this.baselinesCaptured)
            {
                return;
            }

            this.baselineDamage = this.damageEffect != null ? this.damageEffect.Damage : this.damage;
            this.baselineRiposte = this.damageEffect != null
                ? this.damageEffect.RiposteMultiplier
                : this.riposteDamageMultiplier;
            this.baselineWindupDuration = this.windup != null ? this.windup.Duration : 0f;
            this.baselineActiveDuration = this.window != null ? this.window.Duration : 0.12f;
            this.baselineRecoveryDuration = this.recovery != null ? this.recovery.Duration : 0.23f;
            this.baselineHitboxSize = this.resolver != null ? this.resolver.HitboxSize : new Vector3(2f, 1.6f, 1.5f);
            this.baselineForwardOffset = this.resolver != null ? this.resolver.ForwardOffset : 1.3f;
            this.baselineImpactShake = this.impactShake != null ? this.impactShake.Force : 0f;
            if (this.bowShot != null)
            {
                this.baselineDamage = this.bowShot.FullDamage;
                this.baselineMaxDraw = this.charge != null ? this.charge.MaxChargeSeconds : this.baselineMaxDraw;
                this.baselineMinDamageFraction = this.bowShot.MinDamageFraction;
                this.baselineMinSpeed = this.bowShot.MinSpeed;
                this.baselineMaxSpeed = this.bowShot.MaxSpeed;
                this.baselineLifetime = this.bowShot.Lifetime;
                this.baselineArrowSize = this.bowShot.HitboxSize;
            }

            this.baselinesCaptured = true;
        }
    }
}
