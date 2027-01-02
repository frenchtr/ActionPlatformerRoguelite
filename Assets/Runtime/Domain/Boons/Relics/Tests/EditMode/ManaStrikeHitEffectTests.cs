using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class ManaStrikeHitEffectTests
    {
        private const string ManaStrikePath =
            "Assets/Runtime/Content/Boons/Relics/Mana Strike.asset";
        private const string OverchargePath =
            "Assets/Runtime/Content/Offerings/Overcharge.asset";

        [Test]
        public void ManaStrike_IsADataDrivenHitEffect_WithoutTheRuleOrEnchantedManaKey()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(ManaStrikePath);
            var overcharge = AssetDatabase.LoadAssetAtPath<BoonTemplate>(OverchargePath);

            Assert.That(relic, Is.Not.Null);
            Assert.That(relic.Rule, Is.EqualTo(BoonRuleId.None));
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var register = relic.Effects[0] as RegisterManaStrikeHitEffectTemplate;
            Assert.That(register, Is.Not.Null);
            Assert.That(register.BaseCost, Is.EqualTo(4f).Within(0.001f));

            Assert.That(overcharge, Is.Not.Null);
            Assert.That(overcharge.Effects.Count, Is.EqualTo(1));
            var add = overcharge.Effects[0] as AddManaStrikeCostEffectTemplate;
            Assert.That(add, Is.Not.Null);
            Assert.That(add.Amount, Is.EqualTo(2f).Within(0.001f));
            Assert.That(
                System.IO.File.ReadAllText(OverchargePath),
                Does.Not.Contain("enchanted-mana"));
        }

        [Test]
        public void PaidHit_SpendsManaAndAddsTheSameFlatDamage()
        {
            using var fixture = new Fixture();
            fixture.GrantManaStrike();
            fixture.SetMana(20f);

            var dealt = fixture.Hit(10f);

            Assert.That(dealt, Is.EqualTo(14f).Within(0.001f));
            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(16f).Within(0.001f));
        }

        [Test]
        public void UnpaidHit_SpendsNoManaAndLeavesTheHitUnchanged()
        {
            using var fixture = new Fixture();
            fixture.GrantManaStrike();
            fixture.SetMana(3f);

            var dealt = fixture.Hit(10f);

            Assert.That(dealt, Is.EqualTo(10f).Within(0.001f));
            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void TwoOverchargeStacks_SpendEightManaAndAddEightDamage()
        {
            using var fixture = new Fixture();
            fixture.GrantManaStrike();
            fixture.GrantOvercharge();
            fixture.GrantOvercharge();
            fixture.SetMana(20f);

            var dealt = fixture.Hit(10f);

            Assert.That(fixture.Relay.Cost, Is.EqualTo(8f).Within(0.001f));
            Assert.That(dealt, Is.EqualTo(18f).Within(0.001f));
            Assert.That(fixture.Mana.Current.Value, Is.EqualTo(12f).Within(0.001f));
        }

        [Test]
        public void Cards_ShowLiveCostAndDamage()
        {
            using var fixture = new Fixture();
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(ManaStrikePath);
            var overcharge = AssetDatabase.LoadAssetAtPath<BoonTemplate>(OverchargePath);

            var manaStrikeView = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1), fixture.Host);
            var manaStrikeText = CardTextResolver.StripRichText(manaStrikeView.Description);
            Assert.That(manaStrikeText, Does.Contain("4 mana"));
            Assert.That(manaStrikeText, Does.Contain("4 extra damage"));

            fixture.GrantManaStrike();
            fixture.GrantOvercharge();
            fixture.GrantOvercharge();

            manaStrikeView = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1), fixture.Host);
            manaStrikeText = CardTextResolver.StripRichText(manaStrikeView.Description);
            Assert.That(manaStrikeText, Does.Contain("8 mana"));
            Assert.That(manaStrikeText, Does.Contain("8 extra damage"));

            var overchargeView = BoonViews.ForChoice(OfferingChoice.FromBoon(overcharge, 1), fixture.Host);
            var overchargeText = CardTextResolver.StripRichText(overchargeView.Description);
            Assert.That(overchargeText, Does.Contain("8 mana"));
            Assert.That(overchargeText, Does.Contain("8 extra damage"));
        }

        [Test]
        public void Interpreter_DoesNotApplyManaStrike()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.EnchantedEdge, 4f, 0f);
            Assert.That(
                state.ModifyWeaponHit(
                    new WeaponHitQuery { Damage = 10f, BodiesHit = 1, Charge = 1f, TargetHealthFraction = 1f, AttackerHealthFraction = 1f, GroundedSettled = true },
                    new BoonActions()),
                Is.EqualTo(10f).Within(0.001f));
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Player { get; }
            public Mana Mana { get; }
            public ManaStrikeHitRelay Relay { get; }
            public RunHostBehaviour Host { get; }
            public RelicInventoryBehaviour Relics { get; }
            public BoonRulesBehaviour Rules { get; }
            public ScriptableSignalBus Bus { get; }

            public Fixture()
            {
                this.Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.Player = new GameObject(nameof(ManaStrikeHitEffectTests));
                this.Player.SetActive(false);
                var graph = this.Player.AddComponent<PlayerStatGraphBehaviour>();
                graph.ApplyCharacterBases(55f, 2.2f);
                this.Relics = this.Player.AddComponent<RelicInventoryBehaviour>();
                this.Rules = this.Player.AddComponent<BoonRulesBehaviour>();
                this.Relay = this.Player.AddComponent<ManaStrikeHitRelay>();
                var manaBehaviour = this.Player.AddComponent<ManaBehaviour>();
                SetField(manaBehaviour, "signalBus", this.Bus);
                this.Host = this.Player.AddComponent<RunHostBehaviour>();
                Invoke(manaBehaviour, "Awake");
                this.Player.SetActive(true);
                Invoke(this.Host, "Awake");
                this.Mana = manaBehaviour.Mana;
                this.Mana.Reset();
            }

            public void GrantManaStrike()
            {
                var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(ManaStrikePath);
                Assert.That(relic, Is.Not.Null);
                relic.Apply(this.Host);
            }

            public void GrantOvercharge()
            {
                var overcharge = AssetDatabase.LoadAssetAtPath<BoonTemplate>(OverchargePath);
                Assert.That(overcharge, Is.Not.Null);
                overcharge.Apply(this.Host);
            }

            public void SetMana(float amount)
            {
                this.Mana.Current.Base = amount;
            }

            public float Hit(float damage)
            {
                return this.Rules.ModifyWeaponHit(new WeaponHitQuery
                {
                    Damage = damage,
                    BodiesHit = 1,
                    Charge = 1f,
                    TargetHealthFraction = 1f,
                    AttackerHealthFraction = 1f,
                    GroundedSettled = true,
                });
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
