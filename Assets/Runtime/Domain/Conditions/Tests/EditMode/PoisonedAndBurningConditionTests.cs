using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class PoisonedAndBurningConditionTests
    {
        private const string PoisonedPath =
            "Assets/Runtime/Content/Conditions/Templates/Poisoned.asset";
        private const string BurningPath =
            "Assets/Runtime/Content/Conditions/Templates/Burning.asset";
        private const string PhysicalPath =
            "Assets/Runtime/Content/Vitals/Resources/Physical.asset";
        private const string PoisonedTickPath =
            "Assets/Runtime/Content/Effects/Templates/Poisoned Tick Damage.asset";
        private const string BurningTickPath =
            "Assets/Runtime/Content/Effects/Templates/Burning Tick Damage.asset";

        [Test]
        public void PoisonedAsset_TicksThroughADamageEffect_AndDisplaysItsName()
        {
            AssertDotAsset(
                PoisonedPath,
                PoisonedTickPath,
                "Poisoned",
                "Poisoned Tick Damage");
        }

        [Test]
        public void BurningAsset_TicksThroughADamageEffect_AndDisplaysItsName()
        {
            AssertDotAsset(
                BurningPath,
                BurningTickPath,
                "Burning",
                "Burning Tick Damage");
        }

        [Test]
        public void Poisoned_Tick_DealsPhysicalDamageFromMagnitude()
        {
            AssertTickDamage(PoisonedPath, 4f, 96f);
        }

        [Test]
        public void Burning_Tick_DealsPhysicalDamageFromMagnitude()
        {
            AssertTickDamage(BurningPath, 5f, 95f);
        }

        [Test]
        public void Poisoned_Expire_StopsFurtherTicks()
        {
            AssertExpireStopsTicks(PoisonedPath, 4f);
        }

        [Test]
        public void Burning_Expire_StopsFurtherTicks()
        {
            AssertExpireStopsTicks(BurningPath, 5f);
        }

        [Test]
        public void Poisoner_AppliesPoisonedThroughTheAsset()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(PoisonedPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();
            SetField(rules, "poison", template);
            rules.Grant(BoonRuleId.Venom, 10f, 0f);

            rules.ModifyAbilityHit(10f, 1, 1f, 1f, fixture.HealthBehaviour, false);

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(4f).Within(0.001f));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(template));
            Assert.That(fixture.Bank.Conditions[0].Template.DisplayName, Is.EqualTo("Poisoned"));

            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));
        }

        [Test]
        public void PyromancerAndKindling_ApplyBurningThroughTheAsset()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BurningPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();
            SetField(rules, "burn", template);
            rules.Grant(BoonRuleId.Kindling, 0f, 0f);

            rules.ModifyAbilityHit(10f, 1, 1f, 1f, fixture.HealthBehaviour, false);

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(5f).Within(0.001f));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(template));
            Assert.That(fixture.Bank.Conditions[0].Template.DisplayName, Is.EqualTo("Burning"));

            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(95f).Within(0.001f));
        }

        [Test]
        public void PoisonAndBurn_DoNotBuildRuntimeTemplates_OrPatchMagnitude()
        {
            var poisoned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(PoisonedPath);
            var burning = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BurningPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();

            rules.ApplyDot(fixture.HealthBehaviour, "poison", 2f);
            rules.ApplyDot(fixture.HealthBehaviour, "burn", 2f);
            Assert.That(fixture.Bank.Conditions.Count, Is.EqualTo(0));

            SetField(rules, "poison", poisoned);
            SetField(rules, "burn", burning);
            rules.ApplyDot(fixture.HealthBehaviour, "poison", 2f);
            rules.ApplyDot(fixture.HealthBehaviour, "burn", 2f);

            Assert.That(fixture.Bank.Count(poisoned), Is.EqualTo(1));
            Assert.That(fixture.Bank.Count(burning), Is.EqualTo(1));
            Assert.That(Find(fixture.Bank, poisoned).Magnitude, Is.EqualTo(4f).Within(0.001f));
            Assert.That(Find(fixture.Bank, burning).Magnitude, Is.EqualTo(5f).Within(0.001f));
            Assert.That(Find(fixture.Bank, poisoned).Template, Is.SameAs(poisoned));
            Assert.That(Find(fixture.Bank, burning).Template, Is.SameAs(burning));
        }

        private static void AssertDotAsset(
            string conditionPath,
            string tickPath,
            string conditionName,
            string effectName)
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(conditionPath);
            var tick = AssetDatabase.LoadAssetAtPath<DealDamageEffectTemplate>(tickPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(tick, Is.Not.Null);
            Assert.That(template.name, Is.EqualTo(conditionName));
            Assert.That(template.DisplayName, Is.EqualTo(conditionName));
            Assert.That(tick.name, Is.EqualTo(effectName));
            Assert.That(template.Polarity, Is.EqualTo(ConditionPolarity.Negative));
            Assert.That(template.Duration, Is.EqualTo(4f).Within(0.001f));
            Assert.That(template.TickInterval, Is.EqualTo(1f).Within(0.001f));
            Assert.That(template.OnTickedEntries, Is.Not.Null);
            Assert.That(template.OnTickedEntries.Length, Is.EqualTo(1));
            Assert.That(template.OnTickedEntries[0].Ratio, Is.EqualTo(1f).Within(0.001f));
            Assert.That(template.OnTickedEntries[0].Effect, Is.SameAs(tick));
            Assert.That(tick.Amount, Is.EqualTo(0f).Within(0.001f));
            Assert.That(tick.DamageType, Is.SameAs(LoadPhysical()));
            Assert.That(tick.Keyword, Is.Null);
        }

        private static void AssertTickDamage(string path, float magnitude, float remainingHealth)
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(path);
            using var fixture = new Fixture();
            IDamageType seen = null;
            ((ISignalBus)fixture.Bus).Subscribe<DamagedSignal>(signal => seen = signal.Type);

            var applied = fixture.Bank.Apply(template, fixture.Originator, fixture.Target, magnitude);
            Assert.That(applied, Is.Not.Null);
            Assert.That(applied.Magnitude, Is.EqualTo(magnitude).Within(0.001f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            fixture.Bank.Tick(1f);

            Assert.That(fixture.Health.Current.Value, Is.EqualTo(remainingHealth).Within(0.001f));
            Assert.That(seen, Is.SameAs(LoadPhysical()));
        }

        private static void AssertExpireStopsTicks(string path, float magnitude)
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(path);
            using var fixture = new Fixture();
            fixture.Bank.Apply(template, fixture.Originator, fixture.Target, magnitude);

            fixture.Bank.Tick(4.1f);

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(0));
            var afterExpire = fixture.Health.Current.Value;
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(afterExpire).Within(0.001f));
        }

        private static ICondition Find(ConditionBank bank, ConditionTemplate template)
        {
            var conditions = bank.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] != null && ReferenceEquals(conditions[i].Template, template))
                {
                    return conditions[i];
                }
            }

            return null;
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Originator { get; }
            public GameObject Target { get; }
            public ConditionBank Bank { get; }
            public HealthBehaviour HealthBehaviour { get; }
            public Health Health => this.HealthBehaviour.Health;
            public ScriptableSignalBus Bus { get; }

            public Fixture()
            {
                this.Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.Originator = new GameObject("DotOriginator");
                this.Target = new GameObject("DotTarget");
                this.Target.SetActive(false);
                this.HealthBehaviour = this.Target.AddComponent<HealthBehaviour>();
                SetField(this.HealthBehaviour, "signalBus", this.Bus);
                Invoke(this.HealthBehaviour, "Awake");
                this.Bank = this.Target.AddComponent<ConditionBank>();
                this.Target.SetActive(true);
                this.Health.Reset();
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.Target);
                Object.DestroyImmediate(this.Originator);
                Object.DestroyImmediate(this.Bus);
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
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(target, null);
        }

        private static DamageType LoadPhysical()
        {
            return AssetDatabase.LoadAssetAtPath<DamageType>(PhysicalPath);
        }
    }
}
