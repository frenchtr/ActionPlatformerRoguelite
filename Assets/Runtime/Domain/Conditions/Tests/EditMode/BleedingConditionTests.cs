using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class BleedingConditionTests
    {
        private const string BleedingPath =
            "Assets/Runtime/Content/Conditions/Templates/Bleeding.asset";
        private const string PhysicalPath =
            "Assets/Runtime/Content/Vitals/Resources/Physical.asset";

        [Test]
        public void BleedingAsset_TicksThroughADamageEffect_AndHasNoBakedTickDamage()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Bleeding"));
            Assert.That(template.Polarity, Is.EqualTo(ConditionPolarity.Negative));
            Assert.That(template.Duration, Is.EqualTo(4f).Within(0.001f));
            Assert.That(template.MaxStacks, Is.EqualTo(3));
            Assert.That(template.StackRefreshMode, Is.EqualTo(ConditionStackRefreshMode.RefreshAll));
            Assert.That(template.DispelStackMode, Is.EqualTo(ConditionDispelStackMode.All));
            Assert.That(template.PersistsUntilRemoved, Is.False);
            Assert.That(template.TickInterval, Is.EqualTo(1f).Within(0.001f));
            Assert.That(template.OnTickedEntries, Is.Not.Null);
            Assert.That(template.OnTickedEntries.Length, Is.EqualTo(1));
            Assert.That(template.OnTickedEntries[0].Ratio, Is.EqualTo(1f).Within(0.001f));
            Assert.That(template.OnTickedEntries[0].Effect, Is.InstanceOf<DealDamageEffectTemplate>());
            var damage = (DealDamageEffectTemplate)template.OnTickedEntries[0].Effect;
            Assert.That(damage.Amount, Is.EqualTo(0f).Within(0.001f));
            Assert.That(damage.DamageType, Is.SameAs(LoadPhysical()));
            Assert.That(damage.Keyword, Is.SameAs(Keywords.Bleed));
            Assert.That(
                typeof(ConditionTemplate).GetField(
                    "tickDamagePerSecond",
                    BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Null);
            Assert.That(
                typeof(Condition).GetMethod(
                    "TickDamage",
                    BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Null);
        }

        [Test]
        public void Bleeding_Tick_DealsPhysicalDamageFromMagnitude()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            using var fixture = new Fixture();
            IDamageType seen = null;
            ((ISignalBus)fixture.Bus).Subscribe<DamagedSignal>(signal => seen = signal.Type);

            var applied = fixture.Bank.Apply(template, fixture.Originator, fixture.Target, 4f);
            Assert.That(applied, Is.Not.Null);
            Assert.That(applied.Magnitude, Is.EqualTo(4f).Within(0.001f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            fixture.Bank.Tick(1f);

            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));
            Assert.That(seen, Is.SameAs(LoadPhysical()));
        }

        [Test]
        public void Bleeding_Expire_StopsFurtherTicks()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            using var fixture = new Fixture();
            fixture.Bank.Apply(template, fixture.Originator, fixture.Target, 4f);

            fixture.Bank.Tick(4.1f);

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(0));
            var afterExpire = fixture.Health.Current.Value;
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(afterExpire).Within(0.001f));
        }

        [Test]
        public void Bleeding_Dispel_RemovesTheWholeStackGroup()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            using var fixture = new Fixture();
            fixture.Bank.Apply(template, fixture.Originator, fixture.Target, 4f);
            fixture.Bank.Apply(template, fixture.Originator, fixture.Target, 4f);
            Assert.That(fixture.Bank.Count(template), Is.EqualTo(2));

            Assert.That(fixture.Bank.Dispel(fixture.Bank.Conditions[0]), Is.True);
            Assert.That(fixture.Bank.Count(template), Is.EqualTo(0));
        }

        [Test]
        public void Hemorrhage_AppliesBleeding()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();
            SetField(rules, "bleed", template);
            rules.Grant(BoonRuleId.Nicked, 0f, 0f);

            rules.ApplyDot(fixture.HealthBehaviour, "bleed", 0f);

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(4f).Within(0.001f));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(template));

            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));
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
                this.Originator = new GameObject("BleedingOriginator");
                this.Target = new GameObject("BleedingTarget");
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
