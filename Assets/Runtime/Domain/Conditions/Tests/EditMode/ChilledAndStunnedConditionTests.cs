using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ChilledAndStunnedConditionTests
    {
        private const string ChilledPath =
            "Assets/Runtime/Content/Conditions/Templates/Chilled.asset";
        private const string StunnedPath =
            "Assets/Runtime/Content/Conditions/Templates/Stunned.asset";
        private const string ChilledSlowPath =
            "Assets/Runtime/Content/Effects/Templates/Chilled Slow.asset";

        [Test]
        public void ChilledAndStunnedAssets_Exist()
        {
            var chilled = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(ChilledPath);
            var stunned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath);
            var slow = AssetDatabase.LoadAssetAtPath<SlowAttackEffectTemplate>(ChilledSlowPath);

            Assert.That(chilled, Is.Not.Null);
            Assert.That(stunned, Is.Not.Null);
            Assert.That(slow, Is.Not.Null);
            Assert.That(chilled.name, Is.EqualTo("Chilled"));
            Assert.That(chilled.DisplayName, Is.EqualTo("Chilled"));
            Assert.That(stunned.name, Is.EqualTo("Stunned"));
            Assert.That(stunned.DisplayName, Is.EqualTo("Stunned"));
            Assert.That(chilled.Polarity, Is.EqualTo(ConditionPolarity.Negative));
            Assert.That(stunned.Polarity, Is.EqualTo(ConditionPolarity.Negative));
            Assert.That(chilled.Duration, Is.EqualTo(4f).Within(0.001f));
            Assert.That(chilled.OnAppliedEntries, Is.Not.Null);
            Assert.That(chilled.OnAppliedEntries.Length, Is.EqualTo(1));
            Assert.That(chilled.OnAppliedEntries[0].Effect, Is.SameAs(slow));
            Assert.That(chilled.OnAppliedEntries[0].Ratio, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(slow.Amount, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Chilled_SlowsAttacksByFortyPercent_AtMagnitudeOne()
        {
            var chilled = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(ChilledPath);
            using var fixture = new Fixture();
            var applied = fixture.Bank.Apply(chilled, fixture.Originator, fixture.Target, 1f);

            Assert.That(applied, Is.Not.Null);
            Assert.That(ConditionAilments.SlowFraction(applied), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(
                ConditionFactor.Resolve(0f, applied.Magnitude, 0.4f),
                Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(ConditionAilments.ChillTempoScale(fixture.Target), Is.EqualTo(1.4f).Within(0.001f));
        }

        [Test]
        public void Stunned_StopsTheTargetFromActing_ForItsDuration()
        {
            var stunned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath);
            using var fixture = new Fixture();
            fixture.Bank.Apply(stunned, fixture.Originator, fixture.Target, 1f);

            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.True);
            Assert.That(ConditionAilments.IsStunned(fixture.Target), Is.True);

            fixture.Bank.Tick(0.5f);
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.True);

            fixture.Bank.Tick(0.5f);
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.False);
            Assert.That(ConditionAilments.IsStunned(fixture.Target), Is.False);
        }

        [Test]
        public void StunEffect_AppliesStunned_WithTheGrappleDuration()
        {
            var stunned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath);
            using var fixture = new Fixture();

            StunEffect.Apply(
                fixture.Target,
                stunned,
                EffectSourceIdentity.Of(fixture.Originator),
                fixture.Originator,
                1.5f);

            Assert.That(fixture.Bank.Count(stunned), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Time, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.True);

            fixture.Bank.Tick(1.5f);
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.False);
        }

        [Test]
        public void Chilled_ExpireDispelAndRemove_EndTheSlow()
        {
            AssertRemovalEndsChill(Removal.Expire);
            AssertRemovalEndsChill(Removal.Dispel);
            AssertRemovalEndsChill(Removal.Remove);
        }

        [Test]
        public void Stunned_ExpireDispelAndRemove_EndTheGate()
        {
            AssertRemovalEndsStun(Removal.Expire);
            AssertRemovalEndsStun(Removal.Dispel);
            AssertRemovalEndsStun(Removal.Remove);
        }

        [Test]
        public void FrostMage_AppliesChilledThroughTheAsset()
        {
            var chilled = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(ChilledPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();
            SetField(rules, "chill", chilled);
            rules.Grant(BoonRuleId.Rime, 0f, 0f);

            rules.ModifyAbilityHit(10f, 1, 1f, 1f, fixture.HealthBehaviour, false);

            Assert.That(fixture.Bank.Count(chilled), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(1f).Within(0.001f));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(chilled));
            Assert.That(ConditionAilments.ChillTempoScale(fixture.Target), Is.EqualTo(1.4f).Within(0.001f));
        }

        [Test]
        public void Chill_DoesNotBuildARuntimeTemplate()
        {
            var chilled = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(ChilledPath);
            using var fixture = new Fixture();
            var rules = fixture.Originator.AddComponent<BoonRulesBehaviour>();

            rules.ApplyDot(fixture.HealthBehaviour, "chill", 0f);
            Assert.That(fixture.Bank.Conditions.Count, Is.EqualTo(0));

            SetField(rules, "chill", chilled);
            rules.ApplyDot(fixture.HealthBehaviour, "chill", 0f);

            Assert.That(fixture.Bank.Count(chilled), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(chilled));
            Assert.That(fixture.Bank.Conditions[0].Magnitude, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ConditionTemplate_HasNoChillFields()
        {
            Assert.That(typeof(ConditionTemplate).GetProperty("AppliesChill"), Is.Null);
            Assert.That(typeof(ConditionTemplate).GetProperty("ChillScale"), Is.Null);
            Assert.That(typeof(ConditionTemplate).GetField("appliesChill", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
            Assert.That(typeof(ConditionTemplate).GetField("chillScale", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
        }

        private static void AssertRemovalEndsChill(Removal removal)
        {
            var chilled = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(ChilledPath);
            using var fixture = new Fixture();
            var applied = fixture.Bank.Apply(chilled, fixture.Originator, fixture.Target, 1f);
            Assert.That(ConditionAilments.ChillTempoScale(fixture.Target), Is.EqualTo(1.4f).Within(0.001f));

            End(fixture.Bank, applied, chilled, removal);

            Assert.That(fixture.Bank.Count(chilled), Is.EqualTo(0));
            Assert.That(ConditionAilments.ChillTempoScale(fixture.Target), Is.EqualTo(1f).Within(0.001f));
        }

        private static void AssertRemovalEndsStun(Removal removal)
        {
            var stunned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath);
            using var fixture = new Fixture();
            var applied = fixture.Bank.Apply(stunned, fixture.Originator, fixture.Target, 1f);
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.True);

            End(fixture.Bank, applied, stunned, removal);

            Assert.That(fixture.Bank.Count(stunned), Is.EqualTo(0));
            Assert.That(EnemyActionGate.IsBlocked(fixture.Target), Is.False);
        }

        private static void End(
            ConditionBank bank,
            ICondition applied,
            ConditionTemplate template,
            Removal removal)
        {
            switch (removal)
            {
                case Removal.Expire:
                    bank.Tick(template.Duration);
                    break;
                case Removal.Dispel:
                    bank.Dispel(applied);
                    break;
                default:
                    bank.Remove(applied);
                    break;
            }
        }

        private enum Removal
        {
            Expire,
            Dispel,
            Remove,
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Originator { get; }
            public GameObject Target { get; }
            public ConditionBank Bank { get; }
            public HealthBehaviour HealthBehaviour { get; }

            public Fixture()
            {
                this.Originator = new GameObject("AilmentOriginator");
                this.Target = new GameObject("AilmentTarget");
                this.Target.SetActive(false);
                this.HealthBehaviour = this.Target.AddComponent<HealthBehaviour>();
                Invoke(this.HealthBehaviour, "Awake");
                this.Bank = this.Target.AddComponent<ConditionBank>();
                this.Target.SetActive(true);
                this.HealthBehaviour.Health.Reset();
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.Target);
                Object.DestroyImmediate(this.Originator);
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
