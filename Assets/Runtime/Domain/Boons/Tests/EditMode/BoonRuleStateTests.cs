using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonRuleStateTests
    {
        private static WeaponHitQuery Hit(float damage)
        {
            return new WeaponHitQuery { Damage = damage, BodiesHit = 1, Charge = 1f, TargetHealthFraction = 1f, AttackerHealthFraction = 1f, GroundedSettled = true };
        }

        [Test]
        public void Nicked_HitsLighter()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Nicked, 0f, 0f);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(6.5f).Within(0.001f));
        }

        [Test]
        public void ProvenEdge_ClimbsThenCaps()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.ProvenEdge, 0f, 0f);
            var target = new MarkedTarget();
            var query = Hit(10f);
            query.Target = target;
            var first = state.ModifyWeaponHit(query, new BoonActions());
            var second = state.ModifyWeaponHit(query, new BoonActions());
            Assert.That(first, Is.EqualTo(10f).Within(0.001f));
            Assert.That(second, Is.EqualTo(12.5f).Within(0.001f));
        }

        [Test]
        public void IntoThePress_IgnoresArrows()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.IntoThePress, 0f, 0f);
            var single = Hit(10f);
            Assert.That(state.ModifyWeaponHit(single, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
            var pack = Hit(10f);
            pack.BodiesHit = 3;
            Assert.That(state.ModifyWeaponHit(pack, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            var arrow = Hit(10f);
            arrow.IsArrow = true;
            Assert.That(state.ModifyWeaponHit(arrow, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void EnchantedEdge_AddsDamageOnlyWhenPaid()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.EnchantedEdge, 4f, 0f);
            var unpaid = new RecordingActions { Pay = false };
            Assert.That(state.ModifyWeaponHit(Hit(10f), unpaid), Is.EqualTo(10f).Within(0.001f));
            var paid = new RecordingActions { Pay = true };
            Assert.That(state.ModifyWeaponHit(Hit(10f), paid), Is.EqualTo(14f).Within(0.001f));
        }

        [Test]
        public void Smite_BlessesTheNextWeaponHitOnlyWhenManaIsPaid()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Smite, 20f, 0f);
            state.BeginAbility(1f, new RecordingActions { Pay = true });
            Assert.That(state.ModifyAbilityHit(30f, 1, 1f, 1f, null, false, new BoonActions()), Is.EqualTo(0f));
            Assert.That(state.ModifyWeaponHit(Hit(10f), new RecordingActions { Pay = false }), Is.EqualTo(5f).Within(0.001f));
            state.BeginAbility(1f, new BoonActions());
            Assert.That(state.ModifyWeaponHit(Hit(10f), new RecordingActions { Pay = true }), Is.EqualTo(30f).Within(0.001f));
        }

        [Test]
        public void BloodPact_DoesNotDoubleInsideTheInterpreter()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.BloodPact, 0f, 0f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, null, false, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void AllIn_LocksParryAndBackstepAndDoublesWeaponHits()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.AllIn, 0f, 0f);
            Assert.That(state.IsLocked(VerbLock.Parry), Is.True);
            Assert.That(state.IsLocked(VerbLock.Backstep), Is.True);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void TheFrenzy_DoublesDamageAndIncoming()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.TheFrenzy, 0f, 0f);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.MitigateIncoming(10f, false, null, new BoonActions()), Is.EqualTo(15f).Within(0.001f));
        }

        [Test]
        public void Once_LeavesOneAndSeals()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Once, 0f, 0f);
            var actions = new RecordingActions();
            Assert.That(state.FinishIncoming(40f, 12f, actions), Is.EqualTo(11f).Within(0.001f));
            Assert.That(actions.Sealed, Is.True);
            Assert.That(state.ModifyAbilityHit(20f, 1, 1f, 1f, null, false, actions), Is.EqualTo(0f));
        }

        [Test]
        public void TheBite_HealsAQuarterAndThinsOtherHealing()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.TheBite, 2f, 0.15f);
            state.OnGranted(BoonRuleId.TheBite, new BoonActions());
            var actions = new RecordingActions();
            Assert.That(state.ModifyWeaponHit(Hit(8f), actions), Is.EqualTo(8f).Within(0.001f));
            Assert.That(actions.Healed, Is.EqualTo(2f).Within(0.001f));
            Assert.That(state.HealScale, Is.EqualTo(0.15f).Within(0.001f));
        }

        [Test]
        public void Overload_TriplesAbilityAndHalvesWeapon()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Overload, 25f, 1.5f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, null, false, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void FullDraw_StopsBelowAFreeFullDamageTap()
        {
            var shot = new GameObject("shot").AddComponent<BowShot>();
            shot.AddTapFraction(1f);
            Assert.That(shot.MinDamageFraction, Is.EqualTo(BowShot.TapFractionCap).Within(0.001f));
            Object.DestroyImmediate(shot.gameObject);
        }

        private sealed class MarkedTarget : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class RecordingActions : BoonActions
        {
            public bool Pay = true;
            public float Healed;
            public bool Sealed;

            public override bool SpendMana(float amount)
            {
                return this.Pay;
            }

            public override void Heal(float amount)
            {
                this.Healed += amount;
            }

            public override void SealAbility()
            {
                this.Sealed = true;
            }
        }
    }

    public class RuleBoonAssetTests
    {
        [TestCase("Enchanted Edge", 3)]
        [TestCase("Deep Draw", 4)]
        [TestCase("Smite", 5)]
        [TestCase("Earned Breath", 6)]
        [TestCase("Returned", 7)]
        [TestCase("Settled", 8)]
        [TestCase("No Peace", 9)]
        [TestCase("The Bite", 10)]
        [TestCase("Nicked", 11)]
        [TestCase("Venom", 12)]
        [TestCase("Kindling", 13)]
        [TestCase("Rime", 14)]
        [TestCase("Proven Edge", 15)]
        [TestCase("The Quarry", 16)]
        [TestCase("First Blood", 17)]
        [TestCase("Blindside", 18)]
        [TestCase("Full Vein", 19)]
        [TestCase("One Partner", 20)]
        [TestCase("Into the Press", 21)]
        [TestCase("Inside the Guard", 22)]
        [TestCase("Receive It", 23)]
        [TestCase("Untouched Form", 24)]
        [TestCase("Briar", 25)]
        [TestCase("The Veil", 26)]
        [TestCase("Gone", 27)]
        [TestCase("Blink", 28)]
        [TestCase("Leave the Stand", 29)]
        [TestCase("Couched", 30)]
        [TestCase("Set Feet", 31)]
        [TestCase("Hawk", 32)]
        [TestCase("Unbroken Line", 33)]
        [TestCase("The Palm", 34)]
        [TestCase("Overload", 35)]
        [TestCase("Gravity", 36)]
        [TestCase("Leaving Image", 37)]
        [TestCase("One in the Sight", 38)]
        [TestCase("One Gesture", 39)]
        [TestCase("The Marked Soul", 40)]
        [TestCase("The Cadence", 41)]
        [TestCase("Blood Up", 42)]
        [TestCase("The Frenzy", 43)]
        [TestCase("All In", 44)]
        [TestCase("Still Mine", 45)]
        [TestCase("Two Forms", 46)]
        [TestCase("Turned", 47)]
        [TestCase("Kept", 48)]
        [TestCase("Once", 49)]
        [TestCase("Their Work", 50)]
        [TestCase("After the First", 51)]
        [TestCase("Audience", 52)]
        [TestCase("The Build", 53)]
        [TestCase("Seed", 54)]
        [TestCase("In the Plate", 55)]
        [TestCase("No Yield", 56)]
        [TestCase("Occupied", 57)]
        [TestCase("This Ground", 58)]
        [TestCase("Bear", 59)]
        public void RuleBoon_IsTheNamedRelic(string assetName, int rule)
        {
            var path = "Assets/Runtime/Content/Boons/Relics/" + assetName + ".asset";
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            Assert.That(relic, Is.Not.Null, path);
            Assert.That(relic.Rule, Is.EqualTo((BoonRuleId)rule));
            Assert.That(string.IsNullOrEmpty(relic.DisplayName), Is.False);
        }

        [Test]
        public void BowScalars_AreFiltered()
        {
            var far = AssetDatabase.LoadAssetAtPath<WeaponDamageBoon>("Assets/Runtime/Content/Offerings/Far Shot.asset");
            var full = AssetDatabase.LoadAssetAtPath<WeaponDamageBoon>("Assets/Runtime/Content/Offerings/Full Draw.asset");
            var linger = AssetDatabase.LoadAssetAtPath<WeaponDamageBoon>("Assets/Runtime/Content/Offerings/Lingering Edge.asset");
            Assert.That(far.WeaponFilter, Is.EqualTo(WeaponOfferFilter.BowOnly));
            Assert.That(full.WeaponFilter, Is.EqualTo(WeaponOfferFilter.BowOnly));
            Assert.That(linger.WeaponFilter, Is.EqualTo(WeaponOfferFilter.MeleeOnly));
        }

        [Test]
        public void ConditionalMagnitudes_RequireTheirRule()
        {
            var nick = AssetDatabase.LoadAssetAtPath<StatUpgradeBoon>("Assets/Runtime/Content/Offerings/Deeper Nick.asset");
            var edge = AssetDatabase.LoadAssetAtPath<StatUpgradeBoon>("Assets/Runtime/Content/Offerings/Heavier Edge.asset");
            var retreat = AssetDatabase.LoadAssetAtPath<StatUpgradeBoon>("Assets/Runtime/Content/Offerings/Short Retreat.asset");
            Assert.That(nick.RequiresBoonId, Is.EqualTo("nicked"));
            Assert.That(edge.RequiresBoonId, Is.EqualTo("enchanted-edge"));
            Assert.That(retreat.RequiresVerb, Is.EqualTo(VerbLock.Backstep));
            Assert.That(nick.MaxStacks, Is.EqualTo(3));
        }
    }
}
