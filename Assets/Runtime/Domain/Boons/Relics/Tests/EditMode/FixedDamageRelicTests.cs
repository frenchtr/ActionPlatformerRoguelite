using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class FixedDamageRelicTests
    {
        private const string RelicFolder = "Assets/Runtime/Content/Boons/Relics/";
        private const string PhysicalPath =
            "Assets/Runtime/Content/Vitals/Resources/Physical.asset";

        [Test]
        public void Assets_OwnFixedDamageEffects_WithoutRuleDamageNumbers()
        {
            AssertTrigger("Phantom Dash.asset", "phantom-edge", FixedDamageTrigger.DashContact, 25f, BoonRuleId.None, 0f, 0f);
            AssertTrigger("Corpse Burst.asset", "their-work", FixedDamageTrigger.KillNearby, 15f, BoonRuleId.None, 0f, 0f);
            AssertTrigger("Desecration.asset", "this-ground", FixedDamageTrigger.PeriodNearby, 4f, BoonRuleId.ThisGround, 0.8f, 0f);
            AssertTrigger("Shadowstep.asset", "blink", FixedDamageTrigger.DashPass, 12f, BoonRuleId.Blink, 15f, 0.05f);
            AssertTrigger("Poisoner.asset", "venom", FixedDamageTrigger.PoisonedDeathNearby, 10f, BoonRuleId.Venom, 0f, 0f);
            AssertTrigger("Vampirism.asset", "the-bite", FixedDamageTrigger.PeriodSelfSpend, 2f, BoonRuleId.TheBite, 0f, 0.15f);
        }

        [Test]
        public void Cards_ShowTheValueAfterTheDamageTypeLayer()
        {
            using var fixture = new Fixture();
            AssertCard("Phantom Dash.asset", "25 damage", fixture.Host);
            AssertCard("Corpse Burst.asset", "15 damage", fixture.Host);
            AssertCard("Desecration.asset", "4 damage per second", fixture.Host);
            AssertCard("Shadowstep.asset", "12 damage", fixture.Host);
            AssertCard("Poisoner.asset", "10 damage", fixture.Host);
            AssertCard("Vampirism.asset", "2 damage per second", fixture.Host);
        }

        [Test]
        public void PhantomDash_DashContact_DealsTwentyFivePhysical()
        {
            using var fixture = new Fixture();
            fixture.Grant("Phantom Dash.asset");
            var enemy = fixture.CreateEnemy(100f);

            Assert.That(fixture.Relay.TryApplyDashHit(enemy.Body, fixture.Contact), Is.True);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(75f).Within(0.001f));
            Assert.That(fixture.LastDamageType(enemy.Body), Is.SameAs(LoadPhysical()));

            fixture.DestroyEnemy(enemy);
        }

        [Test]
        public void Shadowstep_DashPass_DealsTwelvePhysical()
        {
            using var fixture = new Fixture();
            fixture.Grant("Shadowstep.asset");
            var enemy = fixture.CreateEnemy(100f);

            Assert.That(fixture.Relay.HasDashDamage, Is.True);
            fixture.Relay.TryApplyDashHit(enemy.Body, fixture.Contact);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(88f).Within(0.001f));
            Assert.That(fixture.LastDamageType(enemy.Body), Is.SameAs(LoadPhysical()));

            fixture.DestroyEnemy(enemy);
        }

        [Test]
        public void CorpseBurst_Kill_DealsFifteenNearby_AndCutsAttackPower()
        {
            using var fixture = new Fixture();
            var attackBefore = fixture.Graph.AttackPower.Value;
            fixture.Grant("Corpse Burst.asset");
            Assert.That(fixture.Graph.AttackPower.Value, Is.EqualTo(attackBefore * 0.75f).Within(0.001f));

            var killed = fixture.CreateEnemy(1f);
            var nearby = fixture.CreateEnemy(100f, new Vector3(1f, 0f, 0f));
            fixture.PublishKill(killed.Body);

            Assert.That(nearby.Health.Current.Value, Is.EqualTo(85f).Within(0.001f));
            Assert.That(fixture.LastDamageType(nearby.Body), Is.SameAs(LoadPhysical()));

            fixture.DestroyEnemy(killed);
            fixture.DestroyEnemy(nearby);
        }

        [Test]
        public void Desecration_Period_DealsFourPerSecondNearby()
        {
            using var fixture = new Fixture();
            fixture.Grant("Desecration.asset");
            var enemy = fixture.CreateEnemy(100f, new Vector3(1f, 0f, 0f));

            fixture.Relay.Tick(1f);

            Assert.That(enemy.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));
            Assert.That(fixture.LastDamageType(enemy.Body), Is.SameAs(LoadPhysical()));

            fixture.DestroyEnemy(enemy);
        }

        [Test]
        public void Poisoner_PoisonedDeath_DealsTenNearby()
        {
            using var fixture = new Fixture();
            fixture.Grant("Poisoner.asset");
            var poisoned = fixture.CreateEnemy(1f);
            var nearby = fixture.CreateEnemy(100f, new Vector3(1f, 0f, 0f));
            fixture.Relay.NoteAbilityHit(poisoned.Body);
            fixture.PublishKill(poisoned.Body);

            Assert.That(nearby.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));
            Assert.That(fixture.LastDamageType(nearby.Body), Is.SameAs(LoadPhysical()));

            fixture.DestroyEnemy(poisoned);
            fixture.DestroyEnemy(nearby);
        }

        [Test]
        public void Poisoner_UnpoisonedDeath_DoesNotBurst()
        {
            using var fixture = new Fixture();
            fixture.Grant("Poisoner.asset");
            var killed = fixture.CreateEnemy(1f);
            var nearby = fixture.CreateEnemy(100f, new Vector3(1f, 0f, 0f));
            fixture.PublishKill(killed.Body);

            Assert.That(nearby.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            fixture.DestroyEnemy(killed);
            fixture.DestroyEnemy(nearby);
        }

        [Test]
        public void Vampirism_QuietPeriod_SpendsHealthWithoutHitRules()
        {
            using var fixture = new Fixture();
            fixture.Grant("Vampirism.asset");
            fixture.PlayerHealth.IsInvulnerable = true;
            var before = fixture.PlayerHealth.Health.Current.Value;

            fixture.Relay.Tick(1f);

            Assert.That(fixture.PlayerHealth.Health.Current.Value, Is.EqualTo(before - 2f).Within(0.001f));
            Assert.That(fixture.Damaged, Is.False);
        }

        [Test]
        public void Vampirism_WeaponHit_ResetsTheQuietWindow()
        {
            using var fixture = new Fixture();
            fixture.Grant("Vampirism.asset");
            fixture.Relay.NoteWeaponHit();
            var before = fixture.PlayerHealth.Health.Current.Value;

            fixture.Relay.Tick(1f);

            Assert.That(fixture.PlayerHealth.Health.Current.Value, Is.EqualTo(before).Within(0.001f));
        }

        [Test]
        public void FixedDamage_DoesNotScaleWithAttackPowerOrAbilityPower()
        {
            using var fixture = new Fixture();
            fixture.Graph.SetAttackPowerBase(80f);
            fixture.Graph.ApplyCharacterBases(55f, 40f);
            fixture.Grant("Corpse Burst.asset");
            var killed = fixture.CreateEnemy(1f);
            var nearby = fixture.CreateEnemy(100f, new Vector3(1f, 0f, 0f));
            fixture.PublishKill(killed.Body);

            Assert.That(nearby.Health.Current.Value, Is.EqualTo(85f).Within(0.001f));

            fixture.DestroyEnemy(killed);
            fixture.DestroyEnemy(nearby);
        }

        [Test]
        public void Interpreter_NoLongerDealsTheseFixedDamageValues()
        {
            var state = new BoonRuleState();
            var actions = new RecordingActions();
            state.Grant(BoonRuleId.TheirWork, 15f, 0f);
            state.Grant(BoonRuleId.ThisGround, 0.8f, 4f);
            state.Grant(BoonRuleId.TheBite, 2f, 0.15f);
            state.Grant(BoonRuleId.Venom, 10f, 0f);
            state.Grant(BoonRuleId.Blink, 15f, 0.05f);
            state.OnDashStarted(actions);
            state.Tick(1f, actions);
            state.OnKill(null, false, actions);

            Assert.That(actions.Damaged, Is.EqualTo(0f).Within(0.001f));
            Assert.That(actions.Reflected, Is.EqualTo(0f).Within(0.001f));
            Assert.That(state.DashContactBonus, Is.EqualTo(0f).Within(0.001f));
            Assert.That(state.Pulse, Is.EqualTo(0f).Within(0.001f));
            Assert.That(
                state.ModifyWeaponHit(
                    new WeaponHitQuery { Damage = 10f, BodiesHit = 1, Charge = 1f, TargetHealthFraction = 1f, AttackerHealthFraction = 1f, GroundedSettled = true },
                    actions),
                Is.EqualTo(10f).Within(0.001f));
        }

        private static void AssertTrigger(
            string fileName,
            string id,
            FixedDamageTrigger trigger,
            float magnitude,
            BoonRuleId rule,
            float primary,
            float secondary)
        {
            var relic = Load(fileName);
            Assert.That(relic.Id, Is.EqualTo(id));
            Assert.That(relic.Rule, Is.EqualTo(rule));
            Assert.That(relic.RulePrimary, Is.EqualTo(primary).Within(0.001f));
            Assert.That(relic.RuleSecondary, Is.EqualTo(secondary).Within(0.001f));

            RegisterFixedDamageTriggerEffectTemplate found = null;
            for (var i = 0; i < relic.Effects.Count; i++)
            {
                found = relic.Effects[i] as RegisterFixedDamageTriggerEffectTemplate ?? found;
            }

            Assert.That(found, Is.Not.Null, fileName);
            Assert.That(found.Trigger, Is.EqualTo(trigger));
            Assert.That(found.Magnitude, Is.EqualTo(magnitude).Within(0.001f));
            Assert.That(found.CardValue, Is.EqualTo(magnitude).Within(0.001f));
            Assert.That(found.DamageType, Is.SameAs(LoadPhysical()));
            var deal = found.DamageEffect as DealDamageEffectTemplate;
            if (deal != null)
            {
                Assert.That(deal.Keyword, Is.Null);
            }
        }

        private static void AssertCard(string fileName, string fragment, IRunHost host)
        {
            var relic = Load(fileName);
            var view = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1), host);
            Assert.That(view.Description, Does.Contain(fragment), fileName);
        }

        private static RelicDefinition Load(string fileName)
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(RelicFolder + fileName);
            Assert.That(relic, Is.Not.Null, fileName);
            return relic;
        }

        private static DamageType LoadPhysical()
        {
            return AssetDatabase.LoadAssetAtPath<DamageType>(PhysicalPath);
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Player { get; }
            public PlayerStatGraphBehaviour Graph { get; }
            public HealthBehaviour PlayerHealth { get; }
            public FixedDamageRelicRelay Relay { get; }
            public DashContactDamageModule Contact { get; }
            public RunHostBehaviour Host { get; }
            public ScriptableSignalBus Bus { get; }
            public bool Damaged { get; private set; }

            private readonly System.Collections.Generic.Dictionary<IHasHealth, IDamageType> lastTypes = new();

            public Fixture()
            {
                this.Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.Bus.Initialize();
                this.Player = new GameObject(nameof(FixedDamageRelicTests));
                this.Player.SetActive(false);
                this.Graph = this.Player.AddComponent<PlayerStatGraphBehaviour>();
                this.Graph.ApplyCharacterBases(55f, 2.2f);
                this.Graph.SetAttackPowerBase(20f);
                this.PlayerHealth = this.Player.AddComponent<HealthBehaviour>();
                SetField(this.PlayerHealth, "signalBus", this.Bus);
                this.Player.AddComponent<RelicInventoryBehaviour>();
                this.Player.AddComponent<BoonRulesBehaviour>();
                this.Contact = this.Player.AddComponent<DashContactDamageModule>();
                this.Relay = this.Player.AddComponent<FixedDamageRelicRelay>();
                SetField(this.Relay, "signalBus", this.Bus);
                this.Host = this.Player.AddComponent<RunHostBehaviour>();
                Invoke(this.PlayerHealth, "Awake");
                Invoke(this.Contact, "Awake");
                this.Player.SetActive(true);
                Invoke(this.Host, "Awake");
                Invoke(this.Relay, "OnEnable");
                ((ISignalBus)this.Bus).Subscribe<DamagedSignal>(this.OnDamaged);
            }

            public void Grant(string fileName)
            {
                Load(fileName).Apply(this.Host);
            }

            public Enemy CreateEnemy(float health, Vector3? position = null)
            {
                var enemy = new Enemy(this.Bus, health, position ?? new Vector3(0.5f, 0f, 0f));
                Physics.SyncTransforms();
                return enemy;
            }

            public void DestroyEnemy(Enemy enemy)
            {
                enemy.Dispose();
            }

            public IDamageType LastDamageType(IHasHealth target)
            {
                return this.lastTypes.TryGetValue(target, out var type) ? type : null;
            }

            public void PublishKill(IHasHealth target)
            {
                ((ISignalBus)this.Bus).Publish(new KilledSignal
                {
                    Target = target,
                    Killer = this.Relay,
                });
            }

            public void Dispose()
            {
                ((ISignalBus)this.Bus).Unsubscribe<DamagedSignal>(this.OnDamaged);
                Object.DestroyImmediate(this.Player);
                Object.DestroyImmediate(this.Bus);
            }

            private void OnDamaged(DamagedSignal signal)
            {
                if (signal.Target != null)
                {
                    this.lastTypes[signal.Target] = signal.Type;
                }

                if (signal.Target != null && ReferenceEquals(signal.Target, this.PlayerHealth))
                {
                    this.Damaged = true;
                }
            }
        }

        private sealed class Enemy : System.IDisposable
        {
            private readonly GameObject body;
            private readonly HealthBehaviour health;

            public Enemy(ScriptableSignalBus bus, float maximum, Vector3 position)
            {
                this.body = new GameObject("FixedDamageEnemy");
                this.body.transform.position = position;
                var box = this.body.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 2f, 1f);
                box.center = new Vector3(0f, 1f, 0f);
                this.health = this.body.AddComponent<HealthBehaviour>();
                SetField(this.health, "baseMaximum", maximum);
                SetField(this.health, "signalBus", bus);
                Invoke(this.health, "Awake");
                this.health.Health.Maximum.Base = maximum;
                this.health.Health.Current.Base = maximum;
            }

            public Health Health => this.health.Health;

            public HealthBehaviour Body => this.health;

            public void Dispose()
            {
                Object.DestroyImmediate(this.body);
            }
        }

        private sealed class RecordingActions : BoonActions
        {
            public float Damaged { get; private set; }

            public float Reflected { get; private set; }

            public override void Damage(IHasHealth target, float amount)
            {
                this.Damaged += amount;
            }

            public override void Reflect(IDamageSource source, float amount)
            {
                this.Reflected += amount;
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(target, null);
        }
    }
}
