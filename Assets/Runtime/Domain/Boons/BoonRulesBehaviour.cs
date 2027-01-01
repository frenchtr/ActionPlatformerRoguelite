using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// One component interprets every rule boon on the player.
    /// </summary>
    public sealed class BoonRulesBehaviour : MonoBehaviour, IBoonRules, IIncomingDamageMitigator, IHealingSource, IDamageSource, IManaSpendSource, IManaRestoreSource, IHealthSpendSource
    {
        private static readonly Collider[] Nearby = new Collider[16];

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ConditionTemplate bleed;

        [SerializeField]
        private ConditionTemplate poison;

        [SerializeField]
        private ConditionTemplate burn;

        [SerializeField]
        private ConditionTemplate chill;

        [SerializeField]
        private ConditionTemplate deathMark;

        private readonly BoonRuleState state = new();
        private GameActions actions;
        private bool subscribed;
        private bool mitigatorRegistered;
        private bool wasAirborne;
        private bool justLanded;
        private float sinceDashEnd = 99f;
        private IHasHealth shownDeathMark;

        public BoonRuleState State => this.state;

        public IHasHealth DeathMark => this.state.DeathMark;

        private GameActions Actions => this.actions ??= new GameActions(this);

        public bool SuppressManaRegen => this.state.SuppressManaRegen;

        public bool SuppressDashDamage => this.state.SuppressDashDamage;

        public float DashContactBonus => this.state.DashContactBonus;

        public float HealScale => this.state.HealScale;

        public bool HandlesAbilities => this.state.AffectsAbilities;

        public bool Has(BoonRuleId rule)
        {
            return this.state.Has(rule);
        }

        public bool IsLocked(VerbLock verb)
        {
            return this.state.IsLocked(verb);
        }

        public void Grant(BoonRuleId rule, float primary, float secondary)
        {
            this.state.Grant(rule, primary, secondary);
            this.state.OnGranted(rule, this.Actions);
            this.state.RefreshDeathMark(this.Actions);
            this.TryRegisterMitigator();
            this.SyncDeathMarkVisual();
        }

        public void AddMagnitude(string key, float amount)
        {
            this.state.AddMagnitude(key, amount);
        }

        public float Magnitude(string key)
        {
            return this.state.Magnitude(key);
        }

        public void Clear()
        {
            this.ClearDeathMarkVisual();
            this.state.Clear();
            this.GetComponent<AbilityRoomSeal>()?.Unseal();
        }

        public float ModifyWeaponHit(WeaponHitQuery query)
        {
            if (query == null)
            {
                return 0f;
            }

            this.FillBody(query);
            var scale = this.state.ModifyWeaponHit(query, this.Actions);
            this.SyncDeathMarkVisual();
            return scale;
        }

        public void BeginAbility(float manaFraction)
        {
            this.state.BeginAbility(manaFraction, this.Actions);
        }

        public float ModifyAbilityHit(float damage, int targetCount, float charge, float manaFraction, IHasHealth target, bool sameBeat)
        {
            this.state.NoteEquippedAbility(this.EquippedAbilityId());
            var scaled = this.state.ModifyAbilityHit(damage, targetCount, charge, manaFraction, target, sameBeat, this.Actions);
            this.SyncDeathMarkVisual();
            return scaled;
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            var blocking = this.GetComponent<BlockModule>()?.IsBlocking ?? false;
            return this.state.MitigateIncoming(amount, blocking, source, this.Actions);
        }

        public float FinishIncoming(float amount)
        {
            var current = this.GetComponent<IHasHealth>()?.Health?.Current?.Value ?? amount;
            return this.state.FinishIncoming(amount, current, this.Actions);
        }

        public void OnDashStarted()
        {
            this.sinceDashEnd = 99f;
            this.state.OnDashStarted(this.Actions);
            this.DropImage();
        }

        public void OnDashEnded()
        {
            this.sinceDashEnd = 0f;
            this.state.OnDashEnded(false, this.Actions);
        }

        public void OnBackstep()
        {
            this.state.OnBackstep();
            this.DropImage();
        }

        private void DropImage()
        {
            if (!this.state.Has(BoonRuleId.LeavingImage))
            {
                return;
            }

            var damage = this.GetComponent<IAbilityLoadout>()?.Damage?.Value ?? 0f;
            if (damage <= 0f)
            {
                return;
            }

            var count = Physics.OverlapSphereNonAlloc(this.transform.position, 2.5f, Nearby, ~0, QueryTriggerInteraction.Ignore);
            var self = this.GetComponent<IHasHealth>();
            var targets = 0;
            for (var i = 0; i < count; i++)
            {
                var health = Nearby[i] != null ? Nearby[i].GetComponentInParent<IHasHealth>() : null;
                if (health != null && !ReferenceEquals(health, self) && health.Health != null && health.Health.Current.Value > 0f)
                {
                    targets++;
                }
            }

            for (var i = 0; i < count; i++)
            {
                var health = Nearby[i] != null ? Nearby[i].GetComponentInParent<IHasHealth>() : null;
                if (health == null || ReferenceEquals(health, self) || health.Health == null)
                {
                    continue;
                }

                var amount = this.state.ModifyAbilityHit(damage, targets, 1f, 0f, health, false, this.Actions);
                if (amount > 0f)
                {
                    health.Health.TakeDamage(this, amount, DamageTypes.Physical);
                }
            }
        }

        public void NoteAttacker(IHasHealth attacker)
        {
            this.state.NoteAttacker(attacker);
        }

        private void OnEnable()
        {
            this.Subscribe();
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.ClearDeathMarkVisual();
            this.Unsubscribe();
        }

        private void Update()
        {
            this.sinceDashEnd += UnityEngine.Time.deltaTime;
            var motor = this.GetComponent<CharacterMovementController>()?.Motor;
            var airborne = motor != null && !motor.GroundingStatus.IsStableOnGround;
            this.justLanded = this.wasAirborne && !airborne;
            this.wasAirborne = airborne;
            this.state.Tick(UnityEngine.Time.deltaTime, this.Actions);
            var pulse = this.state.Pulse;
            if (pulse > 0f)
            {
                this.state.ConsumePulse();
                this.PulseNearby(pulse);
            }

            this.SyncDeathMarkVisual();
        }

        private void FillBody(WeaponHitQuery query)
        {
            var movement = this.GetComponent<CharacterMovementController>();
            var motor = movement?.Motor;
            var airborne = motor != null && !motor.GroundingStatus.IsStableOnGround;
            if (!query.Airborne)
            {
                query.Airborne = airborne;
            }

            query.GroundedSettled = motor == null || motor.GroundingStatus.IsStableOnGround;
            query.Moving = motor != null && Mathf.Abs(motor.Velocity.x) > 0.4f;
            query.JustLanded = this.justLanded;
            query.FromDashEnd = query.FromDashEnd || this.sinceDashEnd <= 0.2f;
            if (query.NearbyEnemies <= 1)
            {
                query.NearbyEnemies = this.CountNearby();
            }

            var health = this.GetComponent<IHasHealth>()?.Health;
            if (health?.Maximum != null && health.Maximum.Value > 0f)
            {
                query.AttackerHealthFraction = health.Current.Value / health.Maximum.Value;
            }

            if (query.Target?.Health?.Maximum != null && query.Target.Health.Maximum.Value > 0f)
            {
                query.TargetHealthFraction = query.Target.Health.Current.Value / query.Target.Health.Maximum.Value;
            }

            query.EquippedAbilityId = this.EquippedAbilityId();
            this.state.NoteEquippedAbility(query.EquippedAbilityId);
            query.IsCloaked = query.IsCloaked || this.IsCloaked();
            query.TargetIsStunned = query.TargetIsStunned || IsTargetStunned(query.Target);
            if (!query.FromGrappleStrike)
            {
                var swing = this.GetComponent<SwingDamageEffect>()
                    ?? this.GetComponentInChildren<SwingDamageEffect>(true);
                query.FromGrappleStrike = swing != null && swing.GrappleStrikeArmed;
            }
        }

        private string EquippedAbilityId()
        {
            var equipped = this.GetComponent<IHasEquippedAbility>()
                ?? this.GetComponentInParent<IHasEquippedAbility>();
            return equipped != null ? equipped.EquippedAbilityId : string.Empty;
        }

        private static bool IsTargetStunned(IHasHealth target)
        {
            if (target is not Component component)
            {
                return false;
            }

            var stun = component.GetComponent<StunMark>()
                ?? component.GetComponentInParent<StunMark>();
            return stun != null && stun.IsStunned;
        }

        private bool IsCloaked()
        {
            var bank = this.GetComponent<IConditionBank>()
                ?? this.GetComponentInParent<IConditionBank>();
            var hiding = this.GetComponent<InvisibilityHiding>()
                ?? this.GetComponentInParent<InvisibilityHiding>();
            if (hiding != null && hiding.IsHiddenFromEnemies)
            {
                return true;
            }

            var stage = this.GetComponent<ShadowstepStageCost>()
                ?? this.GetComponentInChildren<ShadowstepStageCost>(true);
            return stage != null && stage.IsCloaked;
        }

        private int CountNearby()
        {
            var count = Physics.OverlapSphereNonAlloc(this.transform.position, 4f, Nearby, ~0, QueryTriggerInteraction.Ignore);
            var enemies = 0;
            var self = this.GetComponent<IHasHealth>();
            for (var i = 0; i < count; i++)
            {
                var health = Nearby[i] != null ? Nearby[i].GetComponentInParent<IHasHealth>() : null;
                if (health != null && !ReferenceEquals(health, self) && health.Health != null && health.Health.Current.Value > 0f)
                {
                    enemies++;
                }
            }

            return Mathf.Max(1, enemies);
        }

        private IHasHealth PickRandomEnemy()
        {
            var hits = Physics.OverlapSphere(this.transform.position, 18f, ~0, QueryTriggerInteraction.Ignore);
            var self = this.GetComponent<IHasHealth>();
            IHasHealth chosen = null;
            var seen = 0;
            for (var i = 0; i < hits.Length; i++)
            {
                var health = hits[i] != null ? hits[i].GetComponentInParent<IHasHealth>() : null;
                if (health == null || ReferenceEquals(health, self) || health.Health == null || health.Health.Current.Value <= 0f)
                {
                    continue;
                }

                if (AlreadySeen(hits, i, health))
                {
                    continue;
                }

                seen++;
                if (UnityEngine.Random.Range(0, seen) == 0)
                {
                    chosen = health;
                }
            }

            return chosen;
        }

        private static bool AlreadySeen(Collider[] hits, int index, IHasHealth health)
        {
            for (var i = 0; i < index; i++)
            {
                var other = hits[i] != null ? hits[i].GetComponentInParent<IHasHealth>() : null;
                if (ReferenceEquals(other, health))
                {
                    return true;
                }
            }

            return false;
        }

        private void PulseNearby(float amount)
        {
            var count = Physics.OverlapSphereNonAlloc(this.transform.position, 3.5f, Nearby, ~0, QueryTriggerInteraction.Ignore);
            var self = this.GetComponent<IHasHealth>();
            for (var i = 0; i < count; i++)
            {
                var health = Nearby[i] != null ? Nearby[i].GetComponentInParent<IHasHealth>() : null;
                if (health == null || ReferenceEquals(health, self) || health.Health == null)
                {
                    continue;
                }

                health.Health.TakeDamage(this, amount, DamageTypes.Physical);
            }
        }

        private void TryRegisterMitigator()
        {
            if (this.mitigatorRegistered)
            {
                return;
            }

            var health = this.GetComponent<HealthBehaviour>()?.Health as HealthModel
                ?? this.GetComponent<IHasHealth>()?.Health as HealthModel;
            if (health == null)
            {
                return;
            }

            health.AddDamageMitigator(this);
            this.mitigatorRegistered = true;
        }

        private void Subscribe()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            ISignalBus bus = this.signalBus;
            bus.Subscribe<RoomEnteredSignal>(this.OnRoom);
            bus.Subscribe<KilledSignal>(this.OnKilled);
            bus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                return;
            }

            ISignalBus bus = this.signalBus;
            bus.Unsubscribe<RoomEnteredSignal>(this.OnRoom);
            bus.Unsubscribe<KilledSignal>(this.OnKilled);
            bus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = false;
        }

        private void OnRoom(RoomEnteredSignal signal)
        {
            this.state.BeginRoom();
            this.state.RefreshDeathMark(this.Actions);
            this.GetComponent<AbilityRoomSeal>()?.Unseal();
            this.SyncDeathMarkVisual();
        }

        private void OnKilled(KilledSignal signal)
        {
            var self = this.GetComponent<IHasHealth>();
            if (signal.Target == null || ReferenceEquals(signal.Target, self) || signal.Killer == null)
            {
                return;
            }

            if (signal.Killer is not Component killer || killer.gameObject != this.gameObject && killer.transform.root != this.transform.root)
            {
                return;
            }

            var byAbility = signal.Killer is AbilityCasterModule;
            this.state.OnKill(signal.Target, byAbility, this.Actions);
            this.SyncDeathMarkVisual();
        }

        private void OnDamaged(DamagedSignal signal)
        {
            var self = this.GetComponent<IHasHealth>();
            if (signal.Target == null || !ReferenceEquals(signal.Target, self))
            {
                return;
            }

            if (signal.Source is Component attacker)
            {
                var health = attacker.GetComponent<IHasHealth>() ?? attacker.GetComponentInParent<IHasHealth>();
                this.state.NoteAttacker(health);
            }
        }

        private ConditionTemplate TemplateFor(string id)
        {
            switch (id)
            {
                case "bleed":
                    return this.bleed != null ? this.bleed : this.bleed = RuntimeDot("Bleeding", 4f, false);
                case "poison":
                    return this.poison != null ? this.poison : this.poison = RuntimeDot("Poisoned", 4f, false);
                case "burn":
                    return this.burn != null ? this.burn : this.burn = RuntimeDot("Burning", 5f, false);
                case "chill":
                    return this.chill != null ? this.chill : this.chill = RuntimeDot("Chilled", 0f, true);
                default:
                    return null;
            }
        }

        private static ConditionTemplate RuntimeDot(string name, float perSecond, bool chill)
        {
            EffectEntry[] ticks = null;
            if (perSecond > 0f)
            {
                var damage = ScriptableObject.CreateInstance<DealDamageEffectTemplate>();
                damage.hideFlags = HideFlags.HideAndDontSave;
                ticks = new[] { new EffectEntry(damage, 1f) };
            }

            return ConditionTemplate.CreateRuntime(
                name,
                4f,
                3,
                false,
                ConditionIncomingMitigation.None,
                1f,
                chill,
                1.4f,
                onTickedEntries: ticks);
        }

        private void SyncDeathMarkVisual()
        {
            var next = this.state.DeathMark;
            if (SameMark(this.shownDeathMark, next) && (next == null || this.HasDeathMarkCondition(next)))
            {
                return;
            }

            this.ClearDeathMarkCondition(this.shownDeathMark);
            this.shownDeathMark = next;
            this.ApplyDeathMarkCondition(next);
        }

        private void ClearDeathMarkVisual()
        {
            this.ClearDeathMarkCondition(this.shownDeathMark);
            this.shownDeathMark = null;
        }

        private void ApplyDeathMarkCondition(IHasHealth target)
        {
            var bank = this.EnsureBank(target);
            var template = this.DeathMarkTemplate();
            if (bank == null || template == null)
            {
                return;
            }

            if (bank.Count(template) == 0)
            {
                bank.Apply(template, this, this.gameObject);
            }
        }

        private void ClearDeathMarkCondition(IHasHealth target)
        {
            var bank = this.FindBank(target);
            if (bank == null)
            {
                return;
            }

            var template = this.DeathMarkTemplate();
            var conditions = bank.Conditions;
            for (var i = conditions.Count - 1; i >= 0; i--)
            {
                var condition = conditions[i];
                if (condition != null && ReferenceEquals(condition.Template, template))
                {
                    bank.Remove(condition);
                }
            }
        }

        private bool HasDeathMarkCondition(IHasHealth target)
        {
            var bank = this.FindBank(target);
            var template = this.DeathMarkTemplate();
            return bank != null && template != null && bank.Count(template) > 0;
        }

        private ConditionTemplate DeathMarkTemplate()
        {
            if (this.deathMark != null)
            {
                return this.deathMark;
            }

            this.deathMark = ConditionTemplate.CreateRuntime(
                "Marked for Death",
                0f,
                1,
                true,
                ConditionIncomingMitigation.None);
            return this.deathMark;
        }

        private ConditionBank EnsureBank(IHasHealth target)
        {
            if (target is not Component component || component == null)
            {
                return null;
            }

            var bank = this.FindBank(target);
            if (bank == null)
            {
                bank = component.gameObject.AddComponent<ConditionBank>();
            }

            bank.AssignSignalBus(this.signalBus);
            return bank;
        }

        private ConditionBank FindBank(IHasHealth target)
        {
            if (target is not Component component || component == null)
            {
                return null;
            }

            return component.GetComponent<ConditionBank>()
                ?? component.GetComponentInParent<ConditionBank>()
                ?? component.GetComponentInChildren<ConditionBank>(true);
        }

        private static bool SameMark(IHasHealth left, IHasHealth right)
        {
            if (left is Component leftComponent && leftComponent == null)
            {
                left = null;
            }

            if (right is Component rightComponent && rightComponent == null)
            {
                right = null;
            }

            return ReferenceEquals(left, right);
        }

        internal void ApplyDot(IHasHealth target, string id, float bonus)
        {
            if (target is not Component component)
            {
                return;
            }

            var bank = component.GetComponent<IConditionBank>() ?? component.GetComponentInParent<IConditionBank>();
            var template = this.TemplateFor(id);
            if (bank == null || template == null)
            {
                return;
            }

            bank.Apply(template, this, this.gameObject, DotMagnitude(id));
            if (bonus != 0f
                && bank is ConditionBank concrete
                && template != this.bleed)
            {
                concrete.ArmLatestTick(template, bonus);
            }
        }

        private static float DotMagnitude(string id)
        {
            switch (id)
            {
                case "bleed":
                    return 4f;
                case "poison":
                    return 4f;
                case "burn":
                    return 5f;
                default:
                    return 1f;
            }
        }

        private sealed class GameActions : BoonActions
        {
            private readonly BoonRulesBehaviour owner;

            public GameActions(BoonRulesBehaviour owner)
            {
                this.owner = owner;
            }

            public override bool SpendMana(float amount)
            {
                var mana = this.owner.GetComponent<IHasMana>()?.Mana;
                if (mana == null || amount <= 0f || mana.Current.Value < amount)
                {
                    return false;
                }

                mana.Spend(this.owner, amount);
                return true;
            }

            public override void RestoreMana(float amount)
            {
                if (amount <= 0f)
                {
                    return;
                }

                this.owner.GetComponent<IHasMana>()?.Mana?.Restore(this.owner, amount);
            }

            public override void Heal(float amount)
            {
                if (amount <= 0f)
                {
                    return;
                }

                this.owner.GetComponent<IHasHealth>()?.Health?.Heal(this.owner, amount);
            }

            public override void Damage(IHasHealth target, float amount)
            {
                if (amount <= 0f)
                {
                    return;
                }

                if (target == null)
                {
                    (this.owner.GetComponent<IHasHealth>()?.Health as HealthModel)?.Spend(this.owner, amount);
                    return;
                }

                target.Health?.TakeDamage(this.owner, amount, DamageTypes.Physical);
            }

            public override void ApplyDot(IHasHealth target, string conditionId, float bonusPerSecond)
            {
                this.owner.ApplyDot(target, conditionId, bonusPerSecond);
            }

            public override void ShrinkMaxHealth(float amount)
            {
                var health = this.owner.GetComponent<IHasHealth>()?.Health;
                if (health?.Maximum is not Stat maximum || amount <= 0f)
                {
                    return;
                }

                maximum.Base = Mathf.Max(1f, maximum.Base - amount);
                if (health.Current is Stat current && current.Base > maximum.Value)
                {
                    current.Base = maximum.Value;
                }
            }

            public override void ReadyDash()
            {
                this.owner.GetComponent<DashModule>()?.Ready();
            }

            public override void SetDashCooldown(float seconds)
            {
                this.owner.GetComponent<DashModule>()?.SetRemainingCooldown(seconds);
            }

            public override void SetDashInvulnerability(float seconds)
            {
                var dash = this.owner.GetComponent<DashModule>();
                if (dash != null)
                {
                    ((IDashTuning)dash).InvulnerabilityDuration = Mathf.Max(0f, seconds);
                }
            }

            public override void AddHealthRegen(float perSecond)
            {
                this.owner.GetComponent<IVitalRegen>()?.AddHealthRegen(perSecond);
            }

            public override void AddMoveSpeed(float amount)
            {
                if (amount == 0f)
                {
                    return;
                }

                var move = this.owner.GetComponent<IHasMoveSpeed>()?.MoveSpeed;
                if (move is Stat stat)
                {
                    stat.AddModifier(new StatModifier(new PriorityModifierGroup(0), ModifierStackingMode.Additive, amount, this.owner));
                }
            }

            public override void Reflect(IDamageSource source, float amount)
            {
                if (amount <= 0f)
                {
                    return;
                }

                if (source is Component component)
                {
                    var health = component.GetComponent<IHasHealth>() ?? component.GetComponentInParent<IHasHealth>();
                    health?.Health?.TakeDamage(this.owner, amount, DamageTypes.Physical);
                    return;
                }

                this.owner.PulseNearby(amount);
            }

            public override void RefundAirJump()
            {
                this.owner.GetComponent<JumpModule>()?.RefundAirJump();
            }

            public override void ShortenRecovery()
            {
                this.owner.GetComponent<WeaponModule>()?.ReduceRecoveryDuration(0.08f);
            }

            public override void LengthenRecovery()
            {
                this.owner.GetComponent<WeaponModule>()?.AddRecoveryDuration(0.08f);
            }

            public override void ReduceParryRange(float amount)
            {
                var parry = this.owner.GetComponent<IParryTuning>();
                if (parry != null)
                {
                    parry.ParryRange = Mathf.Max(0f, parry.ParryRange - amount);
                }
            }

            public override void SealAbility()
            {
                var seal = this.owner.GetComponent<AbilityRoomSeal>();
                if (seal == null)
                {
                    seal = this.owner.gameObject.AddComponent<AbilityRoomSeal>();
                }

                seal.Seal();
            }

            public override void AddAbilityCooldown(float seconds)
            {
                var loadout = this.owner.GetComponent<IAbilityLoadout>();
                if (loadout == null || seconds == 0f)
                {
                    return;
                }

                loadout.SetCooldownDuration(Mathf.Max(AbilityCasterModule.MinimumCooldownDuration, loadout.CooldownDuration + seconds));
            }

            public override IHasHealth PickRandomEnemy()
            {
                return this.owner.PickRandomEnemy();
            }

            public override void ReadyAbility()
            {
                AbilityBoonTuning.ReadyAbility(this.owner.gameObject);
            }

            public override void TuneEquippedAbility(BoonRuleId rule)
            {
                AbilityBoonTuning.Apply(this.owner.gameObject, rule);
            }
        }
    }
}
