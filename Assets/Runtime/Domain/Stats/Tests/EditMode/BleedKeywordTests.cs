using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Stats
{
    public class BleedKeywordTests
    {
        private const string BleedingPath =
            "Assets/Runtime/Content/Conditions/Templates/Bleeding.asset";
        private const string BleedPath =
            "Assets/Runtime/Content/Stats/Resources/Bleed.asset";
        private const string LaceratePath =
            "Assets/Runtime/Content/Offerings/Lacerate.asset";
        private const string HemorrhagePath =
            "Assets/Runtime/Content/Boons/Relics/Hemorrhage.asset";
        private const string TickPath =
            "Assets/Runtime/Content/Effects/Templates/Bleeding Tick Damage.asset";

        [Test]
        public void BleedKeywordAsset_IsIdentityReference_WithNoStringKey()
        {
            var bleed = AssetDatabase.LoadAssetAtPath<Keyword>(BleedPath);
            var tick = AssetDatabase.LoadAssetAtPath<DealDamageEffectTemplate>(TickPath);
            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);

            Assert.That(bleed, Is.Not.Null);
            Assert.That(Keywords.Bleed, Is.SameAs(bleed));
            Assert.That(tick, Is.Not.Null);
            Assert.That(tick.Keyword, Is.SameAs(bleed));
            Assert.That(lacerate, Is.Not.Null);
            Assert.That(lacerate.Effects.Count, Is.EqualTo(1));
            Assert.That(lacerate.Effects[0], Is.InstanceOf<ModifyKeywordEffectTemplate>());
            var modify = (ModifyKeywordEffectTemplate)lacerate.Effects[0];
            Assert.That(modify.Keyword, Is.SameAs(bleed));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(2f).Within(0.001f));
            Assert.That(lacerate.Effects[0], Is.Not.InstanceOf<AddBoonMagnitudeEffectTemplate>());
        }

        [Test]
        public void KeywordLayer_CombinesFlatAndPercent_InSettledOrder()
        {
            var graph = new PlayerStatGraph();
            var bleed = Keywords.Bleed;
            var layer = graph.GetKeyword(bleed);
            Assert.That(layer, Is.Not.Null);
            Assert.That(layer.Base, Is.EqualTo(0f).Within(0.001f));

            layer.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                2f));
            layer.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.PercentAdditive,
                0.5f));
            layer.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Multiplicative,
                2f));

            Assert.That(graph.ScaleKeyword(bleed, 4f), Is.EqualTo(18f).Within(0.001f));
        }

        [Test]
        public void LacerateStacks_RaiseEveryLiveBleedTickByTwoEach()
        {
            using var fixture = new Fixture();
            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);
            fixture.ApplyBleeding(4f);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));

            lacerate.Apply(fixture.Host);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));

            lacerate.Apply(fixture.Host);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(82f).Within(0.001f));

            lacerate.Apply(fixture.Host);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(72f).Within(0.001f));
        }

        [Test]
        public void LaterBleedBonus_RaisesExistingBleeding()
        {
            using var fixture = new Fixture();
            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);
            fixture.ApplyBleeding(4f);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));

            lacerate.Apply(fixture.Host);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));
        }

        [Test]
        public void PercentBleedBonus_ScalesLiveTickDamage()
        {
            using var fixture = new Fixture();
            fixture.ApplyBleeding(4f);
            fixture.Graph.GetKeyword(Keywords.Bleed).AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.PercentAdditive,
                0.5f));

            fixture.Bank.Tick(1f);

            Assert.That(fixture.Health.Current.Value, Is.EqualTo(94f).Within(0.001f));
        }

        [Test]
        public void FlatAndPercentBleed_ScaleExistingStacksTogether()
        {
            using var fixture = new Fixture();
            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);
            fixture.ApplyBleeding(4f);
            fixture.ApplyBleeding(4f);
            lacerate.Apply(fixture.Host);
            fixture.Graph.GetKeyword(Keywords.Bleed).AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.PercentAdditive,
                0.5f));

            fixture.Bank.Tick(1f);

            // Two stacks, each (4 + 2) * 1.5 = 9, total 18.
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(82f).Within(0.001f));
        }

        [Test]
        public void BleedAndLacerate_DoNotUseTheMagnitudeDictionaryOrLatestTickPatch()
        {
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            SetField(rules, "bleed", template);
            rules.Grant(BoonRuleId.Nicked, 0f, 0f);

            rules.ApplyDot(fixture.HealthBehaviour, "bleed", 2f);
            Assert.That(fixture.Bank.Count(template), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(4f).Within(0.001f));

            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(96f).Within(0.001f));

            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);
            lacerate.Apply(fixture.Host);
            fixture.Bank.Tick(1f);
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Originator { get; }
            public GameObject Target { get; }
            public ConditionBank Bank { get; }
            public HealthBehaviour HealthBehaviour { get; }
            public Health Health => this.HealthBehaviour.Health;
            public PlayerStatGraphBehaviour Graph { get; }
            public RunHostBehaviour Host { get; }
            public RelicInventoryBehaviour Relics { get; }
            public ScriptableSignalBus Bus { get; }
            public ConditionTemplate Bleeding { get; }

            public Fixture()
            {
                this.Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.Originator = new GameObject("BleedKeywordOriginator");
                this.Originator.SetActive(false);
                this.Graph = this.Originator.AddComponent<PlayerStatGraphBehaviour>();
                this.Relics = this.Originator.AddComponent<RelicInventoryBehaviour>();
                this.Host = this.Originator.AddComponent<RunHostBehaviour>();
                this.Originator.SetActive(true);
                Invoke(this.Host, "Awake");
                var hemorrhage = AssetDatabase.LoadAssetAtPath<RelicDefinition>(HemorrhagePath);
                Assert.That(hemorrhage, Is.Not.Null);
                Assert.That(this.Relics.TryAdd(hemorrhage), Is.True);

                this.Target = new GameObject("BleedKeywordTarget");
                this.Target.SetActive(false);
                this.HealthBehaviour = this.Target.AddComponent<HealthBehaviour>();
                SetField(this.HealthBehaviour, "signalBus", this.Bus);
                Invoke(this.HealthBehaviour, "Awake");
                this.Bank = this.Target.AddComponent<ConditionBank>();
                this.Target.SetActive(true);
                this.Health.Reset();
                this.Bleeding = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BleedingPath);
            }

            public void ApplyBleeding(float magnitude)
            {
                this.Bank.Apply(this.Bleeding, this.Originator, this.Originator, magnitude);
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
    }
}
