using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SmiteTests
    {
        private const float StartingMana = 100f;
        private readonly System.Collections.Generic.List<GameObject> spawned = new();
        private readonly System.Collections.Generic.List<ConditionTemplate> templates = new();
        private ScriptableSignalBus bus;

        [TearDown]
        public void TearDown()
        {
            for (var i = this.spawned.Count - 1; i >= 0; i--)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();

            for (var i = this.templates.Count - 1; i >= 0; i--)
            {
                if (this.templates[i] != null)
                {
                    Object.DestroyImmediate(this.templates[i]);
                }
            }

            this.templates.Clear();

            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
                this.bus = null;
            }
        }

        [Test]
        public void Hold_SpendsManaInTicks_AndLandsAStackAtTwentyFive()
        {
            var rig = this.CreateRig(StartingMana);

            rig.Trigger.Pull();
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Channeling));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana - 1f).Within(0.001f));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(1f).Within(0.001f));
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));

            this.HoldTicks(rig, 24);

            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana - 25f).Within(0.001f));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(0f).Within(0.001f));
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(1));
        }

        [Test]
        public void EarlyRelease_RefundsOnlyTheUnfinishedReservation()
        {
            var rig = this.CreateRig(StartingMana);

            rig.Trigger.Pull();
            this.HoldTicks(rig, 9);
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(10f).Within(0.001f));
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));

            rig.Trigger.Release();

            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(0f).Within(0.001f));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));
        }

        [Test]
        public void Release_KeepsCompletedStacks()
        {
            var rig = this.CreateRig(StartingMana);

            rig.Trigger.Pull();
            this.HoldTicks(rig, 29);
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(1));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(5f).Within(0.001f));

            rig.Trigger.Release();

            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(1));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana - 25f).Within(0.001f));
        }

        [Test]
        public void Channel_StopsWhenManaCannotPayTheNextTick()
        {
            var rig = this.CreateRig(3f);

            rig.Trigger.Pull();
            this.HoldTicks(rig, 8);

            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(0f).Within(0.001f));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(3f).Within(0.001f));
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));
        }

        [Test]
        public void ChannelStart_BeginsHalfSecondCooldown()
        {
            var rig = this.CreateRig(StartingMana);

            rig.Trigger.Pull();
            Assert.That(rig.Cooldown.Duration, Is.EqualTo(SmiteRules.CooldownSeconds).Within(0.001f));
            Assert.That(rig.Cooldown.IsReady, Is.False);

            rig.Trigger.Release();
            rig.Trigger.Pull();
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            rig.Trigger.Release();

            rig.Ability.Tick(SmiteRules.CooldownSeconds);
            Assert.That(rig.Cooldown.IsReady, Is.True);
            rig.Trigger.Pull();
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Channeling));
        }

        [Test]
        public void MissedWeaponHit_KeepsStacks()
        {
            var rig = this.CreateRig(StartingMana);
            this.InfuseStacks(rig, 1);

            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(1));
            Assert.That(rig.Enemy.Health.Current.Value, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void ConnectingWeaponHit_ConsumesEveryStack_AndBurstsOnlyStruckFoes()
        {
            var rig = this.CreateRig(StartingMana);
            this.InfuseStacks(rig, 2);
            var nearby = this.CreateEnemy(rig.Owner.transform.position + new Vector3(4f, 0f, 0f), 200f);

            this.PublishWeaponHit(rig, rig.Enemy, 10f);

            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));
            Assert.That(
                rig.Enemy.Health.Current.Value,
                Is.EqualTo(200f - 10f - SmiteRules.BurstForStacks(2)).Within(0.001f));
            Assert.That(nearby.Health.Current.Value, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void MultiHitWeaponAttack_DumpsOnce_AndBurstsEachStruckFoe()
        {
            var rig = this.CreateRig(StartingMana);
            this.InfuseStacks(rig, 1);
            var second = this.CreateEnemy(rig.Owner.transform.position + new Vector3(1.5f, 0f, 0f), 200f);

            this.PublishWeaponHit(rig, rig.Enemy, 10f);
            this.PublishWeaponHit(rig, second, 10f);

            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(0));
            Assert.That(
                rig.Enemy.Health.Current.Value,
                Is.EqualTo(200f - 10f - SmiteRules.BurstForStacks(1)).Within(0.001f));
            Assert.That(
                second.Health.Current.Value,
                Is.EqualTo(200f - 10f - SmiteRules.BurstForStacks(1)).Within(0.001f));
        }

        [Test]
        public void BurstDamage_DoesNotRetriggerTheDump()
        {
            var rig = this.CreateRig(StartingMana);
            this.InfuseStacks(rig, 1);
            this.PublishWeaponHit(rig, rig.Enemy, 10f);
            var afterDump = rig.Enemy.Health.Current.Value;
            InvokePrivate(rig.Relay, "Update");

            this.PublishWeaponHit(rig, rig.Enemy, 10f);

            Assert.That(rig.Enemy.Health.Current.Value, Is.EqualTo(afterDump - 10f).Within(0.001f));
        }

        [Test]
        public void DeathMidHold_RefundsReservation_AndStopsTheChannel()
        {
            var rig = this.CreateRig(StartingMana);

            rig.Trigger.Pull();
            this.HoldTicks(rig, 4);
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(5f).Within(0.001f));

            rig.Health.Health.TakeDamage(null, 999f, null);
            rig.Ability.Tick(0.016f);

            Assert.That(rig.Health.Health.IsDead, Is.True);
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Infusion.ReservedMana, Is.EqualTo(0f).Within(0.001f));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));
        }

        [Test]
        public void StackedSmite_KicksTheCameraDown()
        {
            var rig = this.CreateRig(StartingMana);
            this.InfuseStacks(rig, 1);
            rig.Owner.transform.position = new Vector3(3f, 0f, 0f);
            rig.Enemy.transform.position = Vector3.zero;

            var direction = ScreenShakeDirection.ForHit(rig.Weapon, rig.Enemy);

            Assert.That(direction, Is.EqualTo(Vector3.down));
        }

        [Test]
        public void CatalogAsset_ListsSmiteWithHolySwordIcon()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Smite, out var entry), Is.True);
            Assert.That(entry.DisplayName, Is.EqualTo("Smite"));
            Assert.That(entry.Description, Does.Contain("1 mana"));
            Assert.That(entry.Description, Does.Contain("25 reserved mana"));
            Assert.That(entry.Description, Does.Contain("42"));
            Assert.That(entry.Description, Does.Contain("30"));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ChannelHoldTrigger>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ChannelDelivery>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<SmiteInfusion>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<SmiteHitRelay>(), Is.Not.Null);
            Assert.That(
                entry.AbilityPrefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.Smite));
            Assert.That(entry.Icon, Is.Not.Null);
            Assert.That(
                AssetDatabase.GetAssetPath(entry.Icon),
                Is.EqualTo("Assets/ThirdParty/5000FantasyIcons/SkillsIcons/Skillicons/Skill_standart/Paladinskill_01_hollysword.png"));
        }

        [Test]
        public void ConditionAsset_UsesTheSmiteBurstIcon()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(
                "Assets/Runtime/Content/Conditions/Templates/Smite.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(template.Id, Is.EqualTo(SmiteIds.ConditionId));
            Assert.That(template.DisplayName, Is.EqualTo("Smite"));
            Assert.That(template.PersistsUntilRemoved, Is.True);
            Assert.That(template.Icon, Is.Not.Null);
            Assert.That(
                AssetDatabase.GetAssetPath(template.Icon),
                Is.EqualTo("Assets/ThirdParty/5000FantasyIcons/SkillsIcons/Skillicons/Skill_standart/Paladinskill_08_smite.png"));
        }

        private void InfuseStacks(Rig rig, int stacks)
        {
            rig.Trigger.Pull();
            this.HoldTicks(rig, (stacks * (int)SmiteRules.ManaPerStack) - 1);
            rig.Trigger.Release();
            Assert.That(SmiteRules.CountStacks(rig.Owner), Is.EqualTo(stacks));
        }

        private void HoldTicks(Rig rig, int extraTicks)
        {
            for (var i = 0; i < extraTicks; i++)
            {
                rig.Ability.Tick(SmiteRules.ChannelTickSeconds);
            }
        }

        private void PublishWeaponHit(Rig rig, HealthBehaviour target, float amount)
        {
            target.Health.TakeDamage(rig.Weapon, amount, null);
        }

        private Rig CreateRig(float manaAmount)
        {
            var owner = new GameObject("SmiteOwner");
            owner.SetActive(false);
            this.spawned.Add(owner);

            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.bus.Initialize();

            var health = owner.AddComponent<HealthBehaviour>();
            SetField(health, "signalBus", this.bus);
            InvokePrivate(health, "Awake");

            var manaHost = owner.AddComponent<ManaHost>();
            var mana = manaHost.Init(this.bus, manaAmount);

            var bank = owner.AddComponent<ConditionBank>();
            SetField(bank, "signalBus", this.bus);

            var caster = owner.AddComponent<AbilityCasterModule>();
            SetField(caster, "signalBus", this.bus);
            var weapon = owner.AddComponent<WeaponModule>();

            var abilityGo = new GameObject("Smite");
            abilityGo.transform.SetParent(owner.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            var trigger = abilityGo.AddComponent<ChannelHoldTrigger>();
            var channel = abilityGo.AddComponent<ChannelDelivery>();
            channel.TickInterval = SmiteRules.ChannelTickSeconds;
            abilityGo.AddComponent<SelfAim>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            cooldown.SetDuration(SmiteRules.CooldownSeconds);
            var infusion = abilityGo.AddComponent<SmiteInfusion>();
            infusion.StackTemplate = this.CreateStackTemplate();
            var relay = abilityGo.AddComponent<SmiteHitRelay>();
            abilityGo.AddComponent<SignatureAbilityIdentity>().Assign(SignatureAbilityIds.Smite);

            owner.SetActive(true);
            ability.AutoBindFromSiblings();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = SmiteRules.ManaPerTick;
            ability.BindChannelTickComponents(
                new MonoBehaviour[] { manaCost },
                new MonoBehaviour[] { manaCost });
            ability.BindCaster(caster);
            relay.Bind(this.bus, weapon, infusion);

            var enemy = this.CreateEnemy(new Vector3(1f, 0f, 0f), 200f);

            return new Rig
            {
                Owner = owner,
                Health = health,
                Mana = mana,
                Ability = ability,
                Trigger = trigger,
                Cooldown = cooldown,
                Infusion = infusion,
                Weapon = weapon,
                Relay = relay,
                Enemy = enemy,
            };
        }

        private ConditionTemplate CreateStackTemplate()
        {
            var template = ConditionTemplate.CreateRuntime(
                SmiteIds.ConditionId,
                SmiteIds.ConditionName,
                duration: 0f,
                maxStacks: 9999,
                persistsUntilRemoved: true,
                incomingMitigation: ConditionIncomingMitigation.None);
            this.templates.Add(template);
            return template;
        }

        private HealthBehaviour CreateEnemy(Vector3 position, float maximum)
        {
            var enemy = new GameObject("SmiteEnemy");
            this.spawned.Add(enemy);
            enemy.transform.position = position;
            var health = enemy.AddComponent<HealthBehaviour>();
            SetField(health, "signalBus", this.bus);
            SetField(health, "baseMaximum", maximum);
            InvokePrivate(health, "Awake");
            return health;
        }

        private static void SetField(object target, string field, object value)
        {
            target.GetType()
                .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(target, null);
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public HealthBehaviour Health;
            public Mana Mana;
            public Ability Ability;
            public ChannelHoldTrigger Trigger;
            public CooldownCost Cooldown;
            public SmiteInfusion Infusion;
            public WeaponModule Weapon;
            public SmiteHitRelay Relay;
            public HealthBehaviour Enemy;
        }

        private sealed class ManaHost : MonoBehaviour, IHasMana
        {
            public Mana Mana { get; private set; }

            IMana IHasMana.Mana => this.Mana;

            public Mana Init(ISignalBus signalBus, float maximum)
            {
                this.Mana = new Mana(this, signalBus, maximum);
                this.Mana.Reset();
                return this.Mana;
            }

            private void OnDestroy()
            {
                this.Mana?.Dispose();
            }
        }
    }
}
