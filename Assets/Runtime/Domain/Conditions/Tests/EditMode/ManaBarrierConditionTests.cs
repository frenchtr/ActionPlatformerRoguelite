using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ManaBarrierConditionTests
    {
        private const string BarrierPath =
            "Assets/Runtime/Content/Conditions/Templates/Mana Barrier.asset";
        private const string MitigationPath =
            "Assets/Runtime/Content/Effects/Templates/Mana Barrier Mitigation.asset";
        private const string ClearPath =
            "Assets/Runtime/Content/Effects/Templates/Mana Barrier Clear Mitigation.asset";

        [Test]
        public void ManaBarrierAsset_UsesOneDamageMitigatorEffect()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BarrierPath);
            var mitigation = AssetDatabase.LoadAssetAtPath<DamageMitigatorEffectTemplate>(MitigationPath);
            var clear = AssetDatabase.LoadAssetAtPath<RemoveDamageMitigatorEffectTemplate>(ClearPath);

            Assert.That(template, Is.Not.Null);
            Assert.That(mitigation, Is.Not.Null);
            Assert.That(clear, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Mana Barrier"));
            Assert.That(template.PersistsUntilRemoved, Is.True);
            Assert.That(template.OnAppliedEntries, Is.Not.Null);
            Assert.That(template.OnAppliedEntries.Length, Is.EqualTo(1));
            Assert.That(template.OnAppliedEntries[0].Effect, Is.SameAs(mitigation));
            Assert.That(template.OnAppliedEntries[0].Ratio, Is.EqualTo(1f).Within(0.001f));
            Assert.That(template.OnRemovedEntries, Is.Not.Null);
            Assert.That(template.OnRemovedEntries.Length, Is.EqualTo(1));
            Assert.That(template.OnRemovedEntries[0].Effect, Is.SameAs(clear));
            Assert.That(mitigation.MitigationPercentage, Is.EqualTo(0f).Within(0.001f));
            Assert.That(mitigation.MitigationAmount, Is.EqualTo(0f).Within(0.001f));
            Assert.That(
                typeof(Condition).GetField(
                    "absorptionRatio",
                    BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Null);
            Assert.That(
                typeof(ConditionTemplate).GetField(
                    "incomingMitigation",
                    BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Null);
            Assert.That(typeof(Condition).GetMethod("SetAbsorptionRatio"), Is.Null);
            Assert.That(typeof(Condition).GetMethod("ArmSpendManaUntilRemoved"), Is.Null);
        }

        [Test]
        public void RankOneMagnitude_PaysTenPercentFromMana()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BarrierPath);
            using var fixture = new Fixture();
            fixture.Mana.Current.Base = 30f;
            fixture.Bank.Apply(template, fixture.Player, fixture.Player, 0.1f);

            fixture.Health.TakeDamage(null, 50f, null);

            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(25f).Within(0.01f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(55f).Within(0.01f));
        }

        [Test]
        public void EmptyMana_DealsFullHealthDamage()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BarrierPath);
            using var fixture = new Fixture();
            fixture.Mana.Current.Base = 0f;
            fixture.Bank.Apply(template, fixture.Player, fixture.Player, 0.1f);

            fixture.Health.TakeDamage(null, 50f, null);

            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(0f).Within(0.01f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(50f).Within(0.01f));
        }

        [Test]
        public void Removal_StopsMitigation()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(BarrierPath);
            using var fixture = new Fixture();
            var applied = fixture.Bank.Apply(template, fixture.Player, fixture.Player, 0.5f);
            fixture.Bank.Remove(applied);

            fixture.Health.TakeDamage(null, 20f, null);

            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(100f).Within(0.01f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(80f).Within(0.01f));
            Assert.That(fixture.Health.FindDamageMitigator<DamageMitigator>(), Is.Null);
        }

        [Test]
        public void MissingTemplate_DoesNothingAndLogsOneEditorError()
        {
            using var fixture = new Fixture();
            var effect = ScriptableObject.CreateInstance<EnableManaBarrierEffectTemplate>();
            var payload = new EffectPayload(
                EffectHosts.ForObject(fixture.Bank),
                EffectSource.FromBoon(null),
                fixture.Player,
                0.1f);

            LogAssert.Expect(LogType.Error, EnableManaBarrierEffect.MissingTemplateError);
            effect.Create(payload).Invoke();

            Assert.That(fixture.Bank.Conditions.Count, Is.EqualTo(0));
            fixture.Health.TakeDamage(null, 20f, null);
            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(100f).Within(0.01f));
            Assert.That(fixture.Health.Current.Value, Is.EqualTo(80f).Within(0.01f));

            Object.DestroyImmediate(effect);
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Player { get; }
            public ConditionBank Bank { get; }
            public Health Health { get; }
            public Mana Mana { get; }
            public ScriptableSignalBus Bus { get; }

            public Fixture()
            {
                this.Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.Player = new GameObject(nameof(ManaBarrierConditionTests));
                this.Player.SetActive(false);
                var health = this.Player.AddComponent<HealthBehaviour>();
                var mana = this.Player.AddComponent<ManaBehaviour>();
                this.Bank = this.Player.AddComponent<ConditionBank>();
                SetField(health, "signalBus", this.Bus);
                SetField(mana, "signalBus", this.Bus);
                Invoke(health, "Awake");
                Invoke(mana, "Awake");
                Invoke(health, "Start");
                Invoke(mana, "Start");
                this.Player.SetActive(true);
                this.Health = health.Health;
                this.Mana = mana.Mana;
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.Player);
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
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(target, null);
        }
    }
}
