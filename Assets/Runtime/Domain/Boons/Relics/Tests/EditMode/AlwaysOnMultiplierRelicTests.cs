using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class AlwaysOnMultiplierRelicTests
    {
        private const string Folder = "Assets/Runtime/Content/Boons/Relics/";

        [Test]
        public void GlassCannon_AppliesAbilityPowerAttackPowerAndTuningEffects()
        {
            var relic = Load("Glass Cannon.asset");
            Assert.That(relic.Effects.Count, Is.EqualTo(4));
            AssertModify(relic.Effects[0], EffectStatTarget.AbilityPower, ModifierStackingMode.Multiplicative, 3f);
            AssertModify(relic.Effects[1], EffectStatTarget.AttackPower, ModifierStackingMode.Multiplicative, 0.5f);
            var cooldown = relic.Effects[2] as ReduceAbilityCooldownEffectTemplate;
            Assert.That(cooldown, Is.Not.Null);
            Assert.That(cooldown.Amount, Is.EqualTo(-1.5f).Within(0.001f));
            AssertModify(relic.Effects[3], EffectStatTarget.MaximumHealth, ModifierStackingMode.Additive, -25f);

            var player = CreatePlayer();
            var graph = player.GetComponent<PlayerStatGraphBehaviour>();
            var health = player.GetComponent<HealthBehaviour>();
            var caster = player.GetComponent<AbilityCasterModule>();
            var host = player.GetComponent<RunHostBehaviour>();
            var attackBefore = graph.AttackPower.Value;
            var abilityBefore = graph.AbilityPower.Value;
            var healthBefore = health.Health.Maximum.Value;
            var cooldownBefore = caster.CooldownDuration;

            relic.Apply(host);

            Assert.That(graph.AbilityPower.Value, Is.EqualTo(abilityBefore * 3f).Within(0.001f));
            Assert.That(graph.AttackPower.Value, Is.EqualTo(attackBefore * 0.5f).Within(0.001f));
            Assert.That(health.Health.Maximum.Value, Is.EqualTo(healthBefore - 25f).Within(0.001f));
            Assert.That(caster.CooldownDuration, Is.EqualTo(cooldownBefore + 1.5f).Within(0.001f));
            Assert.That(
                player.GetComponent<BoonRulesBehaviour>().State.ModifyAbilityHit(10f, 1, 1f, 1f, null, false, new BoonActions()),
                Is.EqualTo(10f).Within(0.001f));
            Assert.That(
                player.GetComponent<BoonRulesBehaviour>().State.ModifyWeaponHit(
                    new WeaponHitQuery { Damage = 10f, BodiesHit = 1, Charge = 1f, TargetHealthFraction = 1f, AttackerHealthFraction = 1f, GroundedSettled = true },
                    new BoonActions()),
                Is.EqualTo(10f).Within(0.001f));

            Object.DestroyImmediate(player);
        }

        [Test]
        public void Backstab_CardShowsLiveAttackPowerPlusConditionText()
        {
            var relic = Load("Backstab.asset");
            var player = CreatePlayer();
            var graph = player.GetComponent<PlayerStatGraphBehaviour>();
            var host = player.GetComponent<RunHostBehaviour>();
            var view = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1), host);

            Assert.That(view.Description, Does.StartWith("Attack Power " + graph.AttackPower.Value.ToString("0.##") + ". "));
            Assert.That(view.Description, Does.Contain(relic.Description));

            var behind = new BoonRuleState();
            behind.Grant(BoonRuleId.Blindside, 0f, 0f);
            var hit = new WeaponHitQuery { Damage = graph.AttackPower.Value, BodiesHit = 1, IsBehind = true, Charge = 1f, TargetHealthFraction = 1f, AttackerHealthFraction = 1f, GroundedSettled = true };
            Assert.That(behind.ModifyWeaponHit(hit, new BoonActions()), Is.EqualTo(graph.AttackPower.Value * 2f).Within(0.001f));

            Object.DestroyImmediate(player);
        }

        [Test]
        public void Cloudburst_KeepsRollingThunderOnlyScale()
        {
            var relic = Load("Cloudburst.asset");
            Assert.That(relic.Effects.Count, Is.EqualTo(0));
            Assert.That(relic.Rule, Is.EqualTo(BoonRuleId.Cloudburst));

            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Cloudburst, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.RollingThunder);
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(15f).Within(0.001f));
        }

        private static GameObject CreatePlayer()
        {
            var player = new GameObject(nameof(AlwaysOnMultiplierRelicTests));
            player.SetActive(false);
            var graph = player.AddComponent<PlayerStatGraphBehaviour>();
            graph.ApplyCharacterBases(55f, 2.2f);
            player.AddComponent<WeaponModule>();
            var caster = player.AddComponent<AbilityCasterModule>();
            var health = player.AddComponent<HealthBehaviour>();
            player.AddComponent<RelicInventoryBehaviour>();
            player.AddComponent<BoonRulesBehaviour>();
            var host = player.AddComponent<RunHostBehaviour>();
            InvokeAwake(health);
            player.SetActive(true);
            caster.Initialize();
            InvokeAwake(host);
            graph.SetAttackPowerBase(20f);
            return player;
        }

        private static RelicDefinition Load(string fileName)
        {
            var path = Folder + fileName;
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            Assert.That(relic, Is.Not.Null, path);
            return relic;
        }

        private static void AssertModify(
            EffectTemplate effect,
            EffectStatTarget target,
            ModifierStackingMode mode,
            float value)
        {
            var modify = effect as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(target));
            Assert.That(modify.Mode, Is.EqualTo(mode));
            Assert.That(modify.Value, Is.EqualTo(value).Within(0.001f));
        }

        private static void InvokeAwake(object target)
        {
            target.GetType()
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(target, null);
        }

        private sealed class FakeTarget : TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.IHasHealth
        {
            public FakeTarget(float maximum)
            {
                this.Health = new FakeHealth(maximum);
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHealth : IHealth
        {
            public FakeHealth(float maximum)
            {
                this.CurrentStat = new Stat { Base = maximum };
                this.MaximumStat = new Stat { Base = maximum };
            }

            public Stat CurrentStat { get; }

            public Stat MaximumStat { get; }

            public IStat Current => this.CurrentStat;

            public IStat Maximum => this.MaximumStat;

            public void TakeDamage(IDamageSource source, float amount, IDamageType type)
            {
            }

            public void Spend(IHealthSpendSource source, float amount)
            {
            }

            public void NotifySpendRejected(IHealthSpendSource source)
            {
            }

            public void Heal(IHealingSource source, float amount)
            {
            }

            public void Reset()
            {
            }
        }
    }
}
