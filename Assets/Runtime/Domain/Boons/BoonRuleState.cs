using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Interpreter for every rule boon. Combat asks this object. Cards do not get their own classes.
    /// </summary>
    public sealed class BoonRuleState
    {
        public const float VeilWindow = 0.45f;
        public const float BuildDipSeconds = 2.5f;
        public const float GestureWindow = 0.35f;
        public const float BiteQuietSeconds = 1.4f;

        private readonly Dictionary<BoonRuleId, Vector2> tuning = new();
        private readonly HashSet<VerbLock> locks = new();
        private readonly Dictionary<string, float> magnitudes = new();
        private readonly Dictionary<IHasHealth, int> hitsOnTarget = new();
        private readonly Dictionary<IHasHealth, int> abilityHitsOnTarget = new();
        private readonly HashSet<IHasHealth> branded = new();
        private readonly HashSet<IHasHealth> poisoned = new();

        private IHasHealth quarry;
        private IHasHealth deathMark;
        private string equippedAbilityId;
        private int abilityHitIndex;
        private int abilityTargetCount = 1;
        private int waltzChainSize = 1;
        private bool waltzLastStrike;
        private readonly HashSet<IHasHealth> waltzUnique = new();
        private float closeQuartersRemaining;
        private float dropZoneRemaining;
        private bool lastWeaponWasGrapple;
        private IHasHealth lastAttacker;
        private IHasHealth lastWeaponTarget;
        private int provenStreak;
        private int lineStreak;
        private int buildMeter;
        private bool attackerHitThisRoom;
        private bool killedThisRoom;
        private bool untouchedBroken;
        private bool parryRangeCut;
        private bool recentlyDefended;
        private bool blessed;
        private bool leaveTheStandWeak;
        private bool dashSuppressesDamage;
        private float dashContactBonus;
        private bool suppressManaRegen;
        private float veilTimeRemaining = -1f;
        private float sinceWeaponHit = 99f;
        private float sinceAbility = 99f;
        private float sinceBite = 99f;
        private float buildDipRemaining;
        private float rememberedHurt;
        private bool onceUsed;
        private bool abilitySealed;
        private float healScale = 1f;

        public bool SuppressManaRegen => this.suppressManaRegen;

        public bool SuppressDashDamage => this.dashSuppressesDamage;

        public float DashContactBonus => this.dashContactBonus;

        public float HealScale => this.healScale;

        public bool AbilitySealed => this.abilitySealed;

        public bool SameBeatAsWeapon => this.sinceWeaponHit <= GestureWindow;

        public bool SameBeatAsAbility => this.sinceAbility <= GestureWindow;

        public bool Has(BoonRuleId rule)
        {
            return rule != BoonRuleId.None && this.tuning.ContainsKey(rule);
        }

        /// <summary>The living enemy Marked for Death currently hunts, or null.</summary>
        public IHasHealth DeathMark => IsAlive(this.deathMark) ? this.deathMark : null;

        /// <summary>
        /// Picks or clears the Marked for Death target to match the granted rule.
        /// </summary>
        public void RefreshDeathMark(BoonActions actions)
        {
            if (!this.Has(BoonRuleId.MarkedForDeath))
            {
                this.deathMark = null;
                return;
            }

            this.EnsureDeathMark(actions);
        }

        public bool AffectsAbilities =>
            this.Has(BoonRuleId.Smite)
            || this.Has(BoonRuleId.Turned)
            || this.Has(BoonRuleId.Overload)
            || this.Has(BoonRuleId.Gravity)
            || this.Has(BoonRuleId.OneInTheSight)
            || this.Has(BoonRuleId.DeepDraw)
            || this.Has(BoonRuleId.Kindling)
            || this.Has(BoonRuleId.Rime)
            || this.Has(BoonRuleId.Venom)
            || this.Has(BoonRuleId.LeavingImage)
            || this.Has(BoonRuleId.ProvenEdge)
            || this.Has(BoonRuleId.TheMarkedSoul)
            || this.Has(BoonRuleId.OneGesture)
            || this.Has(BoonRuleId.MarkedForDeath)
            || this.Has(BoonRuleId.KillingDrop)
            || this.Has(BoonRuleId.WaltzOpener)
            || this.Has(BoonRuleId.Thunderhead)
            || this.Has(BoonRuleId.Aftershock)
            || this.Has(BoonRuleId.GroundZero)
            || this.Has(BoonRuleId.Crescendo)
            || this.Has(BoonRuleId.FullCard)
            || this.Has(BoonRuleId.LastStep)
            || this.Has(BoonRuleId.Needlework)
            || this.Has(BoonRuleId.SoloTurn)
            || this.Has(BoonRuleId.Conductor)
            || this.Has(BoonRuleId.DistantThunder)
            || this.Has(BoonRuleId.Cloudburst);

        public float Primary(BoonRuleId rule)
        {
            return this.tuning.TryGetValue(rule, out var value) ? value.x : 0f;
        }

        public float Secondary(BoonRuleId rule)
        {
            return this.tuning.TryGetValue(rule, out var value) ? value.y : 0f;
        }

        public bool IsLocked(VerbLock verb)
        {
            return verb != VerbLock.None && this.locks.Contains(verb);
        }

        public void AddMagnitude(string key, float amount)
        {
            if (string.IsNullOrEmpty(key) || amount == 0f)
            {
                return;
            }

            this.magnitudes.TryGetValue(key, out var current);
            this.magnitudes[key] = current + amount;
        }

        public float Magnitude(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return 0f;
            }

            return this.magnitudes.TryGetValue(key, out var value) ? value : 0f;
        }

        public void Grant(BoonRuleId rule, float primary, float secondary)
        {
            if (rule == BoonRuleId.None || this.tuning.ContainsKey(rule))
            {
                return;
            }

            this.tuning[rule] = new Vector2(primary, secondary);
            switch (rule)
            {
                case BoonRuleId.AllIn:
                    this.locks.Add(VerbLock.Parry);
                    this.locks.Add(VerbLock.Backstep);
                    break;
                case BoonRuleId.InThePlate:
                case BoonRuleId.ReceiveIt:
                    this.locks.Add(VerbLock.Parry);
                    break;
                case BoonRuleId.NoYield:
                    this.locks.Add(VerbLock.Backstep);
                    break;
            }
        }

        public void OnGranted(BoonRuleId rule, BoonActions actions)
        {
            if (actions == null || !this.Has(rule))
            {
                return;
            }

            switch (rule)
            {
                case BoonRuleId.Overload:
                    actions.ShrinkMaxHealth(this.Primary(rule));
                    actions.AddAbilityCooldown(this.Secondary(rule));
                    break;
                case BoonRuleId.BloodUp:
                    actions.ShrinkMaxHealth(this.Primary(rule));
                    break;
                case BoonRuleId.Kept:
                    actions.AddHealthRegen(this.Primary(rule));
                    break;
                case BoonRuleId.ThisGround:
                    actions.AddMoveSpeed(-Mathf.Abs(this.Primary(rule)));
                    break;
                case BoonRuleId.EarnedBreath:
                case BoonRuleId.Returned:
                case BoonRuleId.NoPeace:
                    this.suppressManaRegen = true;
                    actions.SuppressManaRegen = true;
                    break;
                case BoonRuleId.TheBite:
                    this.healScale = this.Secondary(rule) > 0f ? this.Secondary(rule) : 0.15f;
                    break;
                case BoonRuleId.Gone:
                    this.dashSuppressesDamage = true;
                    actions.SuppressDashDamage = true;
                    actions.SetDashCooldown(this.Primary(rule) > 0f ? this.Primary(rule) : 1.6f);
                    break;
                case BoonRuleId.SecondShade:
                case BoonRuleId.IronShackle:
                case BoonRuleId.ComeAlong:
                case BoonRuleId.Crater:
                case BoonRuleId.Scatter:
                case BoonRuleId.Encore:
                case BoonRuleId.LongRoll:
                case BoonRuleId.ForkedLightning:
                case BoonRuleId.Afterclap:
                    actions.TuneEquippedAbility(rule);
                    break;
                case BoonRuleId.MarkedForDeath:
                    this.EnsureDeathMark(actions);
                    break;
            }
        }

        public void NoteWaltzStrike(int chainSize, bool lastStrike)
        {
            this.waltzChainSize = Mathf.Max(1, chainSize);
            this.waltzLastStrike = lastStrike;
        }

        public void NoteSkyfallLand()
        {
            if (this.Has(BoonRuleId.DropZone))
            {
                this.dropZoneRemaining = 1.2f;
            }
        }

        public void NoteEquippedAbility(string abilityId)
        {
            this.equippedAbilityId = abilityId ?? string.Empty;
        }

        public void Clear()
        {
            this.tuning.Clear();
            this.locks.Clear();
            this.magnitudes.Clear();
            this.equippedAbilityId = string.Empty;
            this.BeginRoom();
            this.suppressManaRegen = false;
            this.dashSuppressesDamage = false;
            this.dashContactBonus = 0f;
            this.healScale = 1f;
            this.abilitySealed = false;
        }

        public void BeginRoom()
        {
            this.hitsOnTarget.Clear();
            this.abilityHitsOnTarget.Clear();
            this.branded.Clear();
            this.poisoned.Clear();
            this.quarry = null;
            this.deathMark = null;
            this.abilityHitIndex = 0;
            this.abilityTargetCount = 1;
            this.waltzChainSize = 1;
            this.waltzLastStrike = false;
            this.waltzUnique.Clear();
            this.closeQuartersRemaining = 0f;
            this.dropZoneRemaining = 0f;
            this.lastWeaponWasGrapple = false;
            this.lastWeaponTarget = null;
            this.provenStreak = 0;
            this.lineStreak = 0;
            this.buildMeter = 0;
            this.attackerHitThisRoom = false;
            this.killedThisRoom = false;
            this.untouchedBroken = false;
            this.parryRangeCut = false;
            this.recentlyDefended = false;
            this.blessed = false;
            this.leaveTheStandWeak = false;
            this.veilTimeRemaining = -1f;
            this.buildDipRemaining = 0f;
            this.rememberedHurt = 0f;
            this.onceUsed = false;
            this.abilitySealed = false;
        }

        public void Tick(float deltaTime, BoonActions actions)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            this.sinceWeaponHit += deltaTime;
            this.sinceAbility += deltaTime;
            this.sinceBite += deltaTime;
            if (this.veilTimeRemaining > 0f)
            {
                this.veilTimeRemaining -= deltaTime;
            }

            if (this.buildDipRemaining > 0f)
            {
                this.buildDipRemaining = Mathf.Max(0f, this.buildDipRemaining - deltaTime);
            }

            if (this.Has(BoonRuleId.TheBite) && this.sinceBite > BiteQuietSeconds && actions != null)
            {
                var rate = this.Primary(BoonRuleId.TheBite) > 0f ? this.Primary(BoonRuleId.TheBite) : 2f;
                actions.Damage(null, rate * deltaTime);
            }

            if (this.Has(BoonRuleId.ThisGround))
            {
                var rate = this.Secondary(BoonRuleId.ThisGround) > 0f ? this.Secondary(BoonRuleId.ThisGround) : 4f;
                this.Pulse = rate * deltaTime;
            }

            if (this.Has(BoonRuleId.MarkedForDeath))
            {
                this.EnsureDeathMark(actions);
            }

            if (this.closeQuartersRemaining > 0f)
            {
                this.closeQuartersRemaining = Mathf.Max(0f, this.closeQuartersRemaining - deltaTime);
            }

            if (this.dropZoneRemaining > 0f)
            {
                this.dropZoneRemaining = Mathf.Max(0f, this.dropZoneRemaining - deltaTime);
            }
        }

        public float Pulse { get; private set; }

        public void ConsumePulse()
        {
            this.Pulse = 0f;
        }

        public void NoteAttacker(IHasHealth attacker)
        {
            if (attacker != null)
            {
                this.lastAttacker = attacker;
            }
        }

        public void OnBackstep()
        {
            if (this.Has(BoonRuleId.TheVeil))
            {
                this.veilTimeRemaining = VeilWindow;
            }
        }

        public void OnDashStarted(BoonActions actions)
        {
            if (this.Has(BoonRuleId.Blink) && actions != null)
            {
                actions.SpendMana(this.Primary(BoonRuleId.Blink) > 0f ? this.Primary(BoonRuleId.Blink) : 15f);
                var iframes = this.Secondary(BoonRuleId.Blink);
                actions.SetDashInvulnerability(iframes);
                this.dashContactBonus = 12f;
                actions.DashContactBonus = this.dashContactBonus;
            }

            if (this.Has(BoonRuleId.Kept) && actions != null)
            {
                actions.SetDashInvulnerability(0f);
            }

            if (this.Has(BoonRuleId.LeaveTheStand))
            {
                this.leaveTheStandWeak = false;
            }
        }

        public void OnDashEnded(bool killedDuringDash, BoonActions actions)
        {
            if (!this.Has(BoonRuleId.Gone) || killedDuringDash || actions == null)
            {
                return;
            }

            actions.SetDashCooldown(this.Primary(BoonRuleId.Gone) > 0f ? this.Primary(BoonRuleId.Gone) : 1.6f);
        }

        public float ModifyWeaponHit(WeaponHitQuery query, BoonActions actions)
        {
            if (query == null)
            {
                return 0f;
            }

            var damage = Mathf.Max(0f, query.Damage);
            var sameTarget = query.Target != null && ReferenceEquals(query.Target, this.lastWeaponTarget);
            if (query.AttackerWasHitThisRoom || this.attackerHitThisRoom)
            {
                this.provenStreak = 0;
                this.lineStreak = 0;
            }

            if (!sameTarget)
            {
                this.provenStreak = 0;
            }

            var scale = this.WeaponScale(query, sameTarget, ref damage, actions);
            this.sinceWeaponHit = 0f;
            this.recentlyDefended = false;
            this.lastWeaponTarget = query.Target;
            if (query.Target != null)
            {
                this.hitsOnTarget.TryGetValue(query.Target, out var hits);
                this.hitsOnTarget[query.Target] = hits + 1;
            }

            var dealt = Mathf.Max(0f, damage * scale);
            if (this.Has(BoonRuleId.TheBite) && dealt > 0f)
            {
                actions?.Heal(dealt * 0.25f);
                this.sinceBite = 0f;
            }

            return dealt;
        }

        public void BeginAbility(float manaFraction, BoonActions actions)
        {
            this.sinceAbility = 0f;
            this.abilityHitIndex = 0;
            this.waltzUnique.Clear();
            if (this.Has(BoonRuleId.DeepDraw) && actions != null)
            {
                var spend = (this.Primary(BoonRuleId.DeepDraw) > 0f ? this.Primary(BoonRuleId.DeepDraw) : 25f)
                    * Mathf.Clamp01(manaFraction);
                actions.SpendMana(spend);
            }

            if (this.Has(BoonRuleId.Smite))
            {
                this.blessed = true;
            }
        }

        public float ModifyAbilityHit(
            float damage,
            int targetCount,
            float charge,
            float manaFraction,
            IHasHealth target,
            bool sameBeatAsWeapon,
            BoonActions actions)
        {
            if (this.abilitySealed || this.Has(BoonRuleId.Smite))
            {
                damage = 0f;
            }

            if (this.Has(BoonRuleId.Turned))
            {
                var heal = this.rememberedHurt;
                this.rememberedHurt = 0f;
                actions?.Heal(heal);
                return 0f;
            }

            var scale = 1f;
            if (this.Has(BoonRuleId.Overload))
            {
                scale *= 3f;
            }

            if (this.Has(BoonRuleId.Gravity))
            {
                scale *= 0.35f + (0.45f * Mathf.Min(3, Mathf.Max(0, targetCount)));
            }

            if (this.Has(BoonRuleId.OneInTheSight))
            {
                scale *= targetCount <= 1 ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.DeepDraw))
            {
                var fraction = Mathf.Clamp01(manaFraction);
                var full = this.Secondary(BoonRuleId.DeepDraw) > 0f ? this.Secondary(BoonRuleId.DeepDraw) : 1.6f;
                scale *= Mathf.Lerp(0.35f, full, fraction);
                scale *= Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(charge));
            }

            if (this.Has(BoonRuleId.Kindling) || this.Has(BoonRuleId.Rime) || this.Has(BoonRuleId.Venom))
            {
                scale *= 0.5f;
            }

            if (this.Has(BoonRuleId.LeavingImage) || this.Has(BoonRuleId.ProvenEdge))
            {
                scale *= 0.7f;
            }

            if (this.Has(BoonRuleId.TheMarkedSoul))
            {
                var marked = target != null && this.branded.Contains(target);
                scale *= marked ? 2f : 0.5f;
                if (target != null)
                {
                    this.branded.Add(target);
                }
            }

            if (this.Has(BoonRuleId.OneGesture))
            {
                scale *= sameBeatAsWeapon ? 2f : 0.5f;
            }

            this.abilityTargetCount = Mathf.Max(1, targetCount);
            if (target != null)
            {
                this.waltzUnique.Add(target);
            }

            scale *= this.AbilityHuntScale(target, actions);
            this.abilityHitIndex++;
            if (target != null)
            {
                this.abilityHitsOnTarget.TryGetValue(target, out var hits);
                this.abilityHitsOnTarget[target] = hits + 1;
            }

            var amount = Mathf.Max(0f, damage) * scale;
            if (this.Has(BoonRuleId.Venom) && target != null)
            {
                this.poisoned.Add(target);
                actions?.ApplyDot(target, "poison", this.Magnitude("poison"));
            }

            if (this.Has(BoonRuleId.Kindling))
            {
                actions?.ApplyDot(target, "burn", this.Magnitude("burn"));
            }

            if (this.Has(BoonRuleId.Rime))
            {
                actions?.ApplyDot(target, "chill", 0f);
            }

            return amount;
        }

        public float MitigateIncoming(float amount, bool blocking, IDamageSource source, BoonActions actions)
        {
            if (amount <= 0f)
            {
                return amount;
            }

            var scale = 1f;
            if (this.Has(BoonRuleId.TheFrenzy))
            {
                scale *= 1.5f;
            }

            if (this.Has(BoonRuleId.Briar))
            {
                scale *= 1.25f;
                var thorns = this.Primary(BoonRuleId.Briar) > 0f ? this.Primary(BoonRuleId.Briar) : amount;
                actions?.Reflect(source, thorns);
            }

            if (this.Has(BoonRuleId.AfterTheFirst))
            {
                scale *= 1.25f;
            }

            if (this.Has(BoonRuleId.InThePlate))
            {
                scale *= 2f / 3f;
            }

            if (this.Has(BoonRuleId.TwoForms) && this.attackerHitThisRoom)
            {
                scale *= 0.5f;
            }

            if (blocking && this.Has(BoonRuleId.ReceiveIt))
            {
                actions?.Reflect(source, amount * 0.5f);
                this.recentlyDefended = true;
            }

            if (blocking && this.Has(BoonRuleId.NoYield))
            {
                actions?.ShortenRecovery();
                this.recentlyDefended = true;
            }

            if (blocking)
            {
                this.recentlyDefended = true;
            }

            return amount * scale;
        }

        public float FinishIncoming(float amount, float currentHealth, BoonActions actions)
        {
            if (amount <= 0f)
            {
                return amount;
            }

            this.attackerHitThisRoom = true;
            this.provenStreak = 0;
            this.lineStreak = 0;
            this.buildMeter = 0;
            this.buildDipRemaining = BuildDipSeconds;
            this.rememberedHurt += amount;
            if (this.Has(BoonRuleId.UntouchedForm) && !this.untouchedBroken)
            {
                this.untouchedBroken = true;
                if (!this.parryRangeCut)
                {
                    this.parryRangeCut = true;
                    var cut = this.Primary(BoonRuleId.UntouchedForm) > 0f ? this.Primary(BoonRuleId.UntouchedForm) : 0.75f;
                    actions?.ReduceParryRange(cut);
                }
            }

            if (this.Has(BoonRuleId.Once) && !this.onceUsed && amount >= currentHealth && currentHealth > 1f)
            {
                this.onceUsed = true;
                this.abilitySealed = true;
                actions?.SealAbility();
                return currentHealth - 1f;
            }

            return amount;
        }

        public void OnKill(IHasHealth target, bool killedByAbility, BoonActions actions)
        {
            this.killedThisRoom = true;
            if (this.Has(BoonRuleId.Settled))
            {
                actions?.Heal(this.Primary(BoonRuleId.Settled));
                actions?.RestoreMana(this.Secondary(BoonRuleId.Settled));
                actions?.ShrinkMaxHealth(4f);
            }

            if (this.Has(BoonRuleId.NoPeace))
            {
                actions?.RestoreMana(this.Primary(BoonRuleId.NoPeace));
            }

            if (this.Has(BoonRuleId.Seed))
            {
                var heal = this.Primary(BoonRuleId.Seed) > 0f ? this.Primary(BoonRuleId.Seed) : 20f;
                actions?.Heal(heal);
            }

            if (this.Has(BoonRuleId.TheirWork))
            {
                var burst = this.Primary(BoonRuleId.TheirWork) > 0f ? this.Primary(BoonRuleId.TheirWork) : 15f;
                actions?.Reflect(null, burst);
            }

            if (this.Has(BoonRuleId.Venom) && target != null && this.poisoned.Contains(target))
            {
                var burst = this.Primary(BoonRuleId.Venom) > 0f ? this.Primary(BoonRuleId.Venom) : 10f;
                actions?.Reflect(null, burst);
            }

            if (this.Has(BoonRuleId.Gone) || this.Has(BoonRuleId.LeaveTheStand))
            {
                actions?.ReadyDash();
            }

            if (this.Has(BoonRuleId.TheCadence) && killedByAbility)
            {
                actions?.ShortenRecovery();
            }

            if (this.Has(BoonRuleId.MarkedForDeath) && ReferenceEquals(target, this.deathMark))
            {
                this.deathMark = null;
                this.EnsureDeathMark(actions);
            }

            if (this.Has(BoonRuleId.PublicExecution)
                && this.lastWeaponWasGrapple
                && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.Grapple))
            {
                actions?.ReadyAbility();
            }

            if (this.Has(BoonRuleId.HerosReturn)
                && killedByAbility
                && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.Skyfall))
            {
                actions?.ReadyAbility();
            }
        }

        private float WeaponScale(WeaponHitQuery query, bool sameTarget, ref float damage, BoonActions actions)
        {
            var scale = 1f;
            if (this.Has(BoonRuleId.EnchantedEdge))
            {
                var spend = (this.Primary(BoonRuleId.EnchantedEdge) > 0f
                    ? this.Primary(BoonRuleId.EnchantedEdge)
                    : 4f) + this.Magnitude("enchanted-mana");
                if (actions == null || actions.SpendMana(spend))
                {
                    damage += spend;
                }
            }

            if (this.blessed && this.Has(BoonRuleId.Smite))
            {
                this.blessed = false;
                var cost = this.Primary(BoonRuleId.Smite) > 0f ? this.Primary(BoonRuleId.Smite) : 20f;
                var paid = actions == null || actions.SpendMana(cost);
                scale *= paid ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Nicked))
            {
                scale *= 0.65f;
                actions?.ApplyDot(query.Target, "bleed", this.Magnitude("bleed"));
            }

            if (this.Has(BoonRuleId.ProvenEdge))
            {
                this.provenStreak = sameTarget ? this.provenStreak + 1 : 1;
                scale *= Mathf.Min(2f, 1f + (0.25f * (this.provenStreak - 1)));
            }

            if (this.Has(BoonRuleId.TheQuarry))
            {
                if (this.quarry == null && query.Target != null)
                {
                    this.quarry = query.Target;
                }

                scale *= query.Target != null && ReferenceEquals(query.Target, this.quarry) ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.FirstBlood))
            {
                var first = query.Target == null || !this.hitsOnTarget.ContainsKey(query.Target);
                scale *= !query.TargetHasAttacked && first ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Blindside))
            {
                scale *= query.IsBehind ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.FullVein))
            {
                scale *= query.TargetHealthFraction >= 0.6f ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.OnePartner))
            {
                var partner = query.Target != null && ReferenceEquals(query.Target, this.lastAttacker);
                scale *= partner ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.IntoThePress) && !query.IsArrow)
            {
                scale *= query.BodiesHit >= 2 ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.InsideTheGuard))
            {
                var answered = this.recentlyDefended || query.IsRiposte;
                scale *= answered ? 1.45f : 0.75f;
                if (answered)
                {
                    actions?.ShortenRecovery();
                }
            }

            if (this.Has(BoonRuleId.UntouchedForm))
            {
                if (!this.untouchedBroken && query.IsRiposte)
                {
                    scale *= 2f;
                }
                else if (this.untouchedBroken)
                {
                    scale *= 0.7f;
                }
            }

            if (this.Has(BoonRuleId.Returned) && query.IsRiposte)
            {
                scale *= 2f;
                var mana = this.Primary(BoonRuleId.Returned) > 0f ? this.Primary(BoonRuleId.Returned) : 25f;
                actions?.RestoreMana(mana);
            }

            if (this.Has(BoonRuleId.TheVeil))
            {
                scale *= this.veilTimeRemaining > 0f ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.LeaveTheStand))
            {
                if (this.leaveTheStandWeak)
                {
                    scale *= 0.5f;
                }

                this.leaveTheStandWeak = true;
                actions?.ReadyDash();
            }

            if (this.Has(BoonRuleId.Couched))
            {
                scale *= query.FromDashEnd ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.SetFeet) && (query.Airborne || query.FromDashEnd))
            {
                scale *= 0.7f;
            }

            if (this.Has(BoonRuleId.Hawk))
            {
                scale *= query.Airborne ? 3f : 0.5f;
                if (query.Airborne)
                {
                    actions?.RefundAirJump();
                }
            }

            if (this.Has(BoonRuleId.UnbrokenLine))
            {
                if (query.Moving && !this.attackerHitThisRoom)
                {
                    this.lineStreak++;
                    scale *= Mathf.Min(2f, 1f + (0.15f * this.lineStreak));
                }
                else
                {
                    this.lineStreak = 0;
                    scale *= 0.8f;
                }
            }

            if (this.Has(BoonRuleId.ThePalm))
            {
                if (query.JustLanded)
                {
                    scale *= 3f;
                }
                else if (query.Airborne)
                {
                    scale *= 0.5f;
                }
            }

            if (this.Has(BoonRuleId.Overload))
            {
                scale *= 0.5f;
            }

            if (this.Has(BoonRuleId.TheirWork))
            {
                scale *= 0.75f;
            }

            if (this.Has(BoonRuleId.TheMarkedSoul)
                && query.Target != null
                && this.branded.Contains(query.Target))
            {
                scale *= 0.5f;
            }

            if (this.Has(BoonRuleId.OneGesture))
            {
                scale *= this.sinceAbility <= GestureWindow ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.BloodUp))
            {
                if (query.AttackerHealthFraction < 0.5f)
                {
                    scale *= 1.45f;
                }

                if (query.AttackerHealthFraction > 0.7f)
                {
                    actions?.LengthenRecovery();
                }
            }

            if (this.Has(BoonRuleId.TheFrenzy))
            {
                scale *= 2f;
            }

            if (this.Has(BoonRuleId.AllIn))
            {
                scale *= 2f;
            }

            if (this.Has(BoonRuleId.StillMine))
            {
                scale *= query.AttackerWasHitThisRoom || this.attackerHitThisRoom ? 0.5f : 2f;
            }

            if (this.Has(BoonRuleId.TwoForms))
            {
                scale *= this.attackerHitThisRoom ? 0.5f : 2f;
            }

            if (!this.killedThisRoom && (this.Has(BoonRuleId.AfterTheFirst) || this.Has(BoonRuleId.Seed)))
            {
                scale *= 0.5f;
            }
            else if (this.killedThisRoom && this.Has(BoonRuleId.AfterTheFirst))
            {
                scale *= 1.35f;
            }

            if (this.Has(BoonRuleId.Audience))
            {
                if (query.NearbyEnemies <= 1)
                {
                    scale *= 0.5f;
                }
                else if (query.NearbyEnemies >= 3)
                {
                    scale *= 1.5f;
                }
            }

            if (this.Has(BoonRuleId.TheBuild))
            {
                if (this.buildDipRemaining > 0f)
                {
                    scale *= 0.7f;
                }
                else
                {
                    this.buildMeter++;
                    scale *= Mathf.Min(2f, 1f + (0.1f * this.buildMeter));
                }
            }

            if (this.Has(BoonRuleId.Occupied))
            {
                scale *= query.GroundedSettled && !query.FromDashEnd ? 1.35f : 0.6f;
            }

            if (this.Has(BoonRuleId.Bear))
            {
                scale *= 2f;
                actions?.LengthenRecovery();
            }
            else if (this.Has(BoonRuleId.TheCadence))
            {
                actions?.LengthenRecovery();
            }

            if (this.Has(BoonRuleId.EarnedBreath))
            {
                var mana = this.Primary(BoonRuleId.EarnedBreath) > 0f ? this.Primary(BoonRuleId.EarnedBreath) : 8f;
                actions?.RestoreMana(mana);
            }

            scale *= this.WeaponHuntScale(query, actions);
            return scale;
        }

        private float WeaponHuntScale(WeaponHitQuery query, BoonActions actions)
        {
            var scale = 1f;
            var abilityId = !string.IsNullOrEmpty(query.EquippedAbilityId)
                ? query.EquippedAbilityId
                : this.equippedAbilityId;

            if (this.Has(BoonRuleId.UmbralCut) && AbilityMatches(abilityId, SignatureAbilityIds.Shadowstep))
            {
                scale *= query.IsCloaked ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Nightblade) && AbilityMatches(abilityId, SignatureAbilityIds.Shadowstep))
            {
                scale *= query.FromShadowstepStrike ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.FirstCut) && AbilityMatches(abilityId, SignatureAbilityIds.Shadowstep))
            {
                var first = query.Target == null || !this.hitsOnTarget.ContainsKey(query.Target);
                scale *= first ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Cull) && AbilityMatches(abilityId, SignatureAbilityIds.Shadowstep))
            {
                scale *= query.TargetHealthFraction >= 0.6f ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.HangmansPull) && AbilityMatches(abilityId, SignatureAbilityIds.Grapple))
            {
                scale *= query.FromGrappleStrike ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.LineBreaker)
                && AbilityMatches(abilityId, SignatureAbilityIds.Grapple)
                && query.FromGrappleStrike)
            {
                scale *= query.TargetHealthFraction >= 0.6f ? 2f : 0.75f;
            }

            if (this.Has(BoonRuleId.NoEscape)
                && AbilityMatches(abilityId, SignatureAbilityIds.Grapple)
                && query.TargetIsStunned)
            {
                scale *= 2f;
            }

            if (this.Has(BoonRuleId.CloseQuarters)
                && AbilityMatches(abilityId, SignatureAbilityIds.Grapple)
                && this.closeQuartersRemaining > 0f)
            {
                scale *= 1.6f;
            }

            if (this.Has(BoonRuleId.DropZone)
                && AbilityMatches(abilityId, SignatureAbilityIds.Skyfall)
                && this.dropZoneRemaining > 0f)
            {
                scale *= 2f;
            }

            if (this.Has(BoonRuleId.MarkedForDeath))
            {
                this.EnsureDeathMark(actions);
                scale *= this.DeathMarkScale(query.Target);
            }

            this.lastWeaponWasGrapple = query.FromGrappleStrike;
            if (query.FromGrappleStrike && this.Has(BoonRuleId.CloseQuarters))
            {
                this.closeQuartersRemaining = 2.5f;
            }

            return scale;
        }

        private float AbilityHuntScale(IHasHealth target, BoonActions actions)
        {
            var scale = 1f;
            var fraction = HealthFraction(target);

            if (this.Has(BoonRuleId.KillingDrop) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.Skyfall))
            {
                scale *= fraction >= 0.6f ? 2f : 0.5f;
            }

            if (this.Has(BoonRuleId.WaltzOpener) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                var first = target == null || !this.abilityHitsOnTarget.ContainsKey(target);
                scale *= first ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Thunderhead) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.RollingThunder))
            {
                scale *= this.abilityHitIndex == 0 ? 3f : 0.5f;
            }

            if (this.Has(BoonRuleId.Aftershock) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.Skyfall))
            {
                scale *= this.abilityTargetCount >= 2 ? 1.6f : 0.7f;
            }

            if (this.Has(BoonRuleId.GroundZero) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.Skyfall))
            {
                scale *= this.abilityTargetCount <= 1 ? 2f : 0.6f;
            }

            if (this.Has(BoonRuleId.Crescendo) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                scale *= Mathf.Min(2.2f, 1f + (0.12f * this.abilityHitIndex));
            }

            if (this.Has(BoonRuleId.Needlework) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                scale *= Mathf.Min(2f, 1f + (0.2f * this.waltzUnique.Count));
            }

            if (this.Has(BoonRuleId.FullCard) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                scale *= this.waltzChainSize >= 3 ? 1.5f : 0.7f;
            }

            if (this.Has(BoonRuleId.LastStep) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                scale *= this.waltzLastStrike ? 3f : 0.75f;
            }

            if (this.Has(BoonRuleId.SoloTurn) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.FlickeringWaltz))
            {
                scale *= this.waltzChainSize <= 1 ? 2f : 0.7f;
            }

            if (this.Has(BoonRuleId.Conductor) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.RollingThunder))
            {
                scale *= Mathf.Min(2f, 1f + (0.2f * this.waltzUnique.Count));
            }

            if (this.Has(BoonRuleId.DistantThunder) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.RollingThunder))
            {
                scale *= Mathf.Min(2.2f, 1f + (0.1f * this.abilityHitIndex));
            }

            if (this.Has(BoonRuleId.Cloudburst) && AbilityMatches(this.equippedAbilityId, SignatureAbilityIds.RollingThunder))
            {
                scale *= 1.5f;
            }

            if (this.Has(BoonRuleId.MarkedForDeath))
            {
                this.EnsureDeathMark(actions);
                scale *= this.DeathMarkScale(target);
            }

            return scale;
        }

        private float DeathMarkScale(IHasHealth target)
        {
            return target != null && ReferenceEquals(target, this.deathMark) ? 2f : 0.5f;
        }

        private void EnsureDeathMark(BoonActions actions)
        {
            if (IsAlive(this.deathMark))
            {
                return;
            }

            this.deathMark = actions?.PickRandomEnemy();
        }

        private static bool AbilityMatches(string equipped, string required)
        {
            return string.Equals(
                SignatureAbilityIds.Normalize(equipped),
                required,
                StringComparison.Ordinal);
        }

        private static bool IsAlive(IHasHealth target)
        {
            return target?.Health != null && target.Health.Current != null && target.Health.Current.Value > 0f;
        }

        private static float HealthFraction(IHasHealth target)
        {
            if (target?.Health?.Maximum == null || target.Health.Maximum.Value <= 0f)
            {
                return 1f;
            }

            return target.Health.Current.Value / target.Health.Maximum.Value;
        }
    }
}
