using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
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
        public void Nicked_LeavesTheWeaponHitUnscaled()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Nicked, 0f, 0f);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(10f).Within(0.001f));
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
        public void EnchantedEdge_LeavesTheWeaponHitUnscaled()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.EnchantedEdge, 4f, 0f);
            var unpaid = new RecordingActions { Pay = false };
            Assert.That(state.ModifyWeaponHit(Hit(10f), unpaid), Is.EqualTo(10f).Within(0.001f));
            var paid = new RecordingActions { Pay = true };
            Assert.That(state.ModifyWeaponHit(Hit(10f), paid), Is.EqualTo(10f).Within(0.001f));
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
        public void AllIn_LocksParryAndBackstepWithoutScalingWeaponHits()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.AllIn, 0f, 0f);
            Assert.That(state.IsLocked(VerbLock.Parry), Is.True);
            Assert.That(state.IsLocked(VerbLock.Backstep), Is.True);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void TheFrenzy_RaisesIncomingWithoutScalingWeaponHits()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.TheFrenzy, 0f, 0f);
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(10f).Within(0.001f));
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
        public void Overload_LeavesAbilityAndWeaponHitsUnscaled()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Overload, 25f, 1.5f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, null, false, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(Hit(10f), new BoonActions()), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void Blindside_DoublesBehindAndHalvesTheRest()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Blindside, 0f, 0f);
            var behind = Hit(10f);
            behind.IsBehind = true;
            var front = Hit(10f);
            Assert.That(state.ModifyWeaponHit(behind, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(front, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void UmbralCut_TriplesCloakedHitsAndHalvesTheRest()
        {
            var state = ShadowstepState(BoonRuleId.UmbralCut);
            var cloaked = Hit(10f);
            cloaked.IsCloaked = true;
            cloaked.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            var visible = Hit(10f);
            visible.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            Assert.That(state.ModifyWeaponHit(cloaked, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(visible, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void Nightblade_TriplesShadowstepStrikes()
        {
            var state = ShadowstepState(BoonRuleId.Nightblade);
            var strike = Hit(10f);
            strike.FromShadowstepStrike = true;
            strike.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            var swing = Hit(10f);
            swing.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            Assert.That(state.ModifyWeaponHit(strike, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(swing, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void FirstCut_TriplesTheOpeningHitOnEachEnemy()
        {
            var state = ShadowstepState(BoonRuleId.FirstCut);
            var firstEnemy = new FakeTarget(100f);
            var secondEnemy = new FakeTarget(100f);
            var first = Hit(10f);
            first.Target = firstEnemy;
            first.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            var again = Hit(10f);
            again.Target = firstEnemy;
            again.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            var other = Hit(10f);
            other.Target = secondEnemy;
            other.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            Assert.That(state.ModifyWeaponHit(first, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(again, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(other, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
        }

        [Test]
        public void Cull_DoublesHitsOnHealthyEnemies()
        {
            var state = ShadowstepState(BoonRuleId.Cull);
            var healthy = Hit(10f);
            healthy.TargetHealthFraction = 0.8f;
            healthy.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            var wounded = Hit(10f);
            wounded.TargetHealthFraction = 0.4f;
            wounded.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            Assert.That(state.ModifyWeaponHit(healthy, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(wounded, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void MarkedForDeath_DoublesTheMarkedEnemyAndRemakesOnKill()
        {
            var state = ShadowstepState(BoonRuleId.MarkedForDeath);
            var marked = new FakeTarget(100f);
            var other = new FakeTarget(100f);
            var actions = new RecordingActions { NextEnemy = marked };
            var markedHit = Hit(10f);
            markedHit.Target = marked;
            var otherHit = Hit(10f);
            otherHit.Target = other;
            Assert.That(state.ModifyWeaponHit(markedHit, actions), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.DeathMark, Is.SameAs(marked));
            Assert.That(state.ModifyWeaponHit(otherHit, actions), Is.EqualTo(5f).Within(0.001f));

            marked.HealthModel.Spend(null, 100f);
            actions.NextEnemy = other;
            state.OnKill(marked, false, actions);
            Assert.That(state.DeathMark, Is.SameAs(other));
            var next = Hit(10f);
            next.Target = other;
            Assert.That(state.ModifyWeaponHit(next, actions), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void HangmansPull_TriplesGrappleArrivalHits()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.HangmansPull, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Grapple);
            var arrival = Hit(10f);
            arrival.FromGrappleStrike = true;
            arrival.EquippedAbilityId = SignatureAbilityIds.Grapple;
            var swing = Hit(10f);
            swing.EquippedAbilityId = SignatureAbilityIds.Grapple;
            Assert.That(state.ModifyWeaponHit(arrival, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(swing, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void KillingDrop_DoublesSkyfallHitsOnHealthyEnemies()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.KillingDrop, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Skyfall);
            var healthy = new FakeTarget(100f, 80f);
            var wounded = new FakeTarget(100f, 40f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, healthy, false, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, wounded, false, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void WaltzOpener_TriplesTheFirstWaltzHitOnEachEnemy()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.WaltzOpener, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.FlickeringWaltz);
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void Thunderhead_TriplesTheFirstEnemyInTheRoll()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Thunderhead, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.RollingThunder);
            state.BeginAbility(1f, new BoonActions());
            var first = new FakeTarget(100f);
            var second = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 2, 1f, 1f, first, false, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 2, 1f, 1f, second, false, new BoonActions()), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void NoEscape_DoublesWeaponHitsOnStunnedEnemies()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.NoEscape, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Grapple);
            var stunned = Hit(10f);
            stunned.EquippedAbilityId = SignatureAbilityIds.Grapple;
            stunned.TargetIsStunned = true;
            var free = Hit(10f);
            free.EquippedAbilityId = SignatureAbilityIds.Grapple;
            Assert.That(state.ModifyWeaponHit(stunned, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(free, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void CloseQuarters_BoostsFollowUpWeaponHitsAfterAGrappleArrival()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.CloseQuarters, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Grapple);
            var arrival = Hit(10f);
            arrival.FromGrappleStrike = true;
            arrival.EquippedAbilityId = SignatureAbilityIds.Grapple;
            var followUp = Hit(10f);
            followUp.EquippedAbilityId = SignatureAbilityIds.Grapple;
            Assert.That(state.ModifyWeaponHit(arrival, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
            Assert.That(state.ModifyWeaponHit(followUp, new BoonActions()), Is.EqualTo(16f).Within(0.001f));
        }

        [Test]
        public void Aftershock_RewardsCrowdedSkyfallLandings()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Aftershock, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Skyfall);
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 2, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(16f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(7f).Within(0.001f));
        }

        [Test]
        public void GroundZero_RewardsALoneSkyfallTarget()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.GroundZero, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Skyfall);
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 3, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void DropZone_DoublesWeaponHitsJustAfterSkyfallLands()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.DropZone, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Skyfall);
            var before = Hit(10f);
            before.EquippedAbilityId = SignatureAbilityIds.Skyfall;
            Assert.That(state.ModifyWeaponHit(before, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
            state.NoteSkyfallLand();
            var after = Hit(10f);
            after.EquippedAbilityId = SignatureAbilityIds.Skyfall;
            Assert.That(state.ModifyWeaponHit(after, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void Crescendo_GrowsAcrossWaltzStrikes()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Crescendo, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.FlickeringWaltz);
            state.BeginAbility(1f, new BoonActions());
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(11.2f).Within(0.001f));
        }

        [Test]
        public void LastStep_TriplesTheFinalWaltzStrike()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.LastStep, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.FlickeringWaltz);
            var enemy = new FakeTarget(100f);
            state.NoteWaltzStrike(2, false);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(7.5f).Within(0.001f));
            state.NoteWaltzStrike(2, true);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(30f).Within(0.001f));
        }

        [Test]
        public void SoloTurn_DoublesAOneEnemyWaltz()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.SoloTurn, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.FlickeringWaltz);
            var enemy = new FakeTarget(100f);
            state.NoteWaltzStrike(1, true);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(20f).Within(0.001f));
            state.NoteWaltzStrike(3, false);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(7f).Within(0.001f));
        }

        [Test]
        public void Conductor_GrowsWithUniqueThunderTargets()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Conductor, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.RollingThunder);
            state.BeginAbility(1f, new BoonActions());
            var first = new FakeTarget(100f);
            var second = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, first, false, new BoonActions()), Is.EqualTo(12f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, second, false, new BoonActions()), Is.EqualTo(14f).Within(0.001f));
        }

        [Test]
        public void DistantThunder_GrowsAcrossTheRoll()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.DistantThunder, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.RollingThunder);
            state.BeginAbility(1f, new BoonActions());
            var first = new FakeTarget(100f);
            var second = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, first, false, new BoonActions()), Is.EqualTo(10f).Within(0.001f));
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, second, false, new BoonActions()), Is.EqualTo(11f).Within(0.001f));
        }

        [Test]
        public void Cloudburst_BoostsEveryThunderHit()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.Cloudburst, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.RollingThunder);
            var enemy = new FakeTarget(100f);
            Assert.That(state.ModifyAbilityHit(10f, 1, 1f, 1f, enemy, false, new BoonActions()), Is.EqualTo(15f).Within(0.001f));
        }

        [Test]
        public void PublicExecution_ReadiesGrappleAfterAnArrivalKill()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.PublicExecution, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Grapple);
            var arrival = Hit(10f);
            arrival.FromGrappleStrike = true;
            arrival.EquippedAbilityId = SignatureAbilityIds.Grapple;
            state.ModifyWeaponHit(arrival, new BoonActions());
            var actions = new RecordingActions();
            state.OnKill(new FakeTarget(100f), false, actions);
            Assert.That(actions.Readied, Is.EqualTo(1));
        }

        [Test]
        public void HerosReturn_ReadiesSkyfallAfterASkyfallKill()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.HerosReturn, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Skyfall);
            var actions = new RecordingActions();
            state.OnKill(new FakeTarget(100f), true, actions);
            Assert.That(actions.Readied, Is.EqualTo(1));
        }

        [Test]
        public void CrimsonBrand_LeavesTheWeaponHitUnscaled_ThenDetonates()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.CrimsonBrand, BoonRuleState.CrimsonBrandDelay, 1f);
            var target = new FakeTarget(100f);
            var query = Hit(10f);
            query.Target = target;
            var actions = new RecordingActions();

            Assert.That(state.ModifyWeaponHit(query, actions), Is.EqualTo(10f).Within(0.001f));
            Assert.That(actions.Damaged, Is.EqualTo(0f).Within(0.001f));

            state.Tick(BoonRuleState.CrimsonBrandDelay - 0.05f, actions);
            Assert.That(actions.Damaged, Is.EqualTo(0f).Within(0.001f));

            state.Tick(0.06f, actions);
            Assert.That(actions.Damaged, Is.EqualTo(10f).Within(0.001f));
            Assert.That(actions.LastDamaged, Is.SameAs(target));
        }

        [Test]
        public void SpellEcho_LeavesTheAbilityHitUnscaled_ThenEchoes()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.SpellEcho, BoonRuleState.SpellEchoDelay, 1f);
            Assert.That(state.AffectsAbilities, Is.True);
            var target = new FakeTarget(100f);
            var actions = new RecordingActions();

            Assert.That(
                state.ModifyAbilityHit(12f, 1, 1f, 1f, target, false, actions),
                Is.EqualTo(12f).Within(0.001f));
            Assert.That(actions.Damaged, Is.EqualTo(0f).Within(0.001f));

            state.Tick(BoonRuleState.SpellEchoDelay, actions);
            Assert.That(actions.Damaged, Is.EqualTo(12f).Within(0.001f));
            Assert.That(actions.LastDamaged, Is.SameAs(target));
        }

        [Test]
        public void SpellEcho_EchoesAbilityWeaponStrikes_AndIgnoresPlainWeaponHits()
        {
            var state = new BoonRuleState();
            state.Grant(BoonRuleId.SpellEcho, BoonRuleState.SpellEchoDelay, 1f);
            var target = new FakeTarget(100f);
            var actions = new RecordingActions();

            var plain = Hit(10f);
            plain.Target = target;
            state.ModifyWeaponHit(plain, actions);
            state.Tick(BoonRuleState.SpellEchoDelay, actions);
            Assert.That(actions.Damaged, Is.EqualTo(0f).Within(0.001f));

            var grapple = Hit(10f);
            grapple.Target = target;
            grapple.FromGrappleStrike = true;
            state.ModifyWeaponHit(grapple, actions);
            state.Tick(BoonRuleState.SpellEchoDelay, actions);
            Assert.That(actions.Damaged, Is.EqualTo(10f).Within(0.001f));

            var shadowstep = Hit(8f);
            shadowstep.Target = target;
            shadowstep.FromShadowstepStrike = true;
            state.ModifyWeaponHit(shadowstep, actions);
            state.Tick(BoonRuleState.SpellEchoDelay, actions);
            Assert.That(actions.Damaged, Is.EqualTo(18f).Within(0.001f));
        }

        [Test]
        public void FullDraw_StopsBelowAFreeFullDamageTap()
        {
            var shot = new GameObject("shot").AddComponent<BowShot>();
            shot.AddTapFraction(1f);
            Assert.That(shot.MinDamageFraction, Is.EqualTo(BowShot.TapFractionCap).Within(0.001f));
            Object.DestroyImmediate(shot.gameObject);
        }

        private static BoonRuleState ShadowstepState(BoonRuleId rule)
        {
            var state = new BoonRuleState();
            state.Grant(rule, 0f, 0f);
            state.NoteEquippedAbility(SignatureAbilityIds.Shadowstep);
            return state;
        }

        private sealed class MarkedTarget : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class FakeTarget : IHasHealth
        {
            public FakeTarget(float maximum, float current = -1f)
            {
                this.HealthModel = new FakeHealth(maximum, current < 0f ? maximum : current);
            }

            public FakeHealth HealthModel { get; }

            public IHealth Health => this.HealthModel;
        }

        private sealed class FakeHealth : IHealth
        {
            public FakeHealth(float maximum, float current)
            {
                this.MaximumStat = new Stat { Base = maximum };
                this.CurrentStat = new Stat { Base = current };
            }

            public Stat CurrentStat { get; }

            public Stat MaximumStat { get; }

            public IStat Current => this.CurrentStat;

            public IStat Maximum => this.MaximumStat;

            public void TakeDamage(IDamageSource source, float amount, IDamageType type)
            {
                this.Spend(null, amount);
            }

            public void Spend(IHealthSpendSource source, float amount)
            {
                this.CurrentStat.Base = Mathf.Max(0f, this.CurrentStat.Base - amount);
            }

            public void NotifySpendRejected(IHealthSpendSource source)
            {
            }

            public void Heal(IHealingSource source, float amount)
            {
                this.CurrentStat.Base = Mathf.Min(this.MaximumStat.Value, this.CurrentStat.Base + amount);
            }

            public void Reset()
            {
                this.CurrentStat.Base = this.MaximumStat.Value;
            }
        }

        private sealed class RecordingActions : BoonActions
        {
            public bool Pay = true;
            public float Healed;
            public float Damaged;
            public IHasHealth LastDamaged;
            public bool Sealed;
            public IHasHealth NextEnemy;
            public int Readied;

            public override bool SpendMana(float amount)
            {
                return this.Pay;
            }

            public override void Heal(float amount)
            {
                this.Healed += amount;
            }

            public override void Damage(IHasHealth target, float amount)
            {
                this.Damaged += amount;
                this.LastDamaged = target;
            }

            public override void SealAbility()
            {
                this.Sealed = true;
            }

            public override IHasHealth PickRandomEnemy()
            {
                return this.NextEnemy;
            }

            public override void ReadyAbility()
            {
                this.Readied++;
            }
        }
    }

    public class RuleBoonAssetTests
    {
        [TestCase("Overchannel", 4)]
        [TestCase("Smite", 5)]
        [TestCase("Spellblade", 6)]
        [TestCase("Perfect Riposte", 7)]
        [TestCase("Blood Tithe", 8)]
        [TestCase("Soul Feast", 9)]
        [TestCase("Vampirism", 10)]
        [TestCase("Hemorrhage", 11)]
        [TestCase("Poisoner", 12)]
        [TestCase("Pyromancer", 13)]
        [TestCase("Frost Mage", 14)]
        [TestCase("Combo", 15)]
        [TestCase("Hunter's Mark", 16)]
        [TestCase("Ambusher", 17)]
        [TestCase("Backstab", 18)]
        [TestCase("Opening Cut", 19)]
        [TestCase("Nemesis", 20)]
        [TestCase("Whirlwind", 21)]
        [TestCase("Duelist", 22)]
        [TestCase("Spiked Bulwark", 23)]
        [TestCase("Flawless", 24)]
        [TestCase("Thorns", 25)]
        [TestCase("Feint", 26)]
        [TestCase("Vanish", 27)]
        [TestCase("Shadowstep", 28)]
        [TestCase("Skirmisher", 29)]
        [TestCase("Couched Lance", 30)]
        [TestCase("Grounded", 31)]
        [TestCase("Skyhunter", 32)]
        [TestCase("Blade Dance", 33)]
        [TestCase("Crushing Landing", 34)]
        [TestCase("Glass Cannon", 35)]
        [TestCase("Gravity Well", 36)]
        [TestCase("Mirror Image", 37)]
        [TestCase("Headshot", 38)]
        [TestCase("Spellweaving", 39)]
        [TestCase("Brand", 40)]
        [TestCase("Battlerhythm", 41)]
        [TestCase("Last Stand", 42)]
        [TestCase("Reckless", 43)]
        [TestCase("Berserker", 44)]
        [TestCase("Untouchable", 45)]
        [TestCase("Shapeshifter", 46)]
        [TestCase("Martyr", 47)]
        [TestCase("Trollblood", 48)]
        [TestCase("Cheat Death", 49)]
        [TestCase("Corpse Burst", 0)]
        [TestCase("Executioner", 51)]
        [TestCase("Warlord", 52)]
        [TestCase("Momentum", 53)]
        [TestCase("Hunter's Rite", 54)]
        [TestCase("Ironclad", 55)]
        [TestCase("Immovable", 56)]
        [TestCase("Stalwart", 57)]
        [TestCase("Desecration", 58)]
        [TestCase("Juggernaut", 59)]
        [TestCase("Umbral Cut", 60)]
        [TestCase("Nightblade", 61)]
        [TestCase("First Cut", 62)]
        [TestCase("Cull", 63)]
        [TestCase("Marked for Death", 64)]
        [TestCase("Hangman's Pull", 65)]
        [TestCase("Killing Drop", 66)]
        [TestCase("Waltz Opener", 67)]
        [TestCase("Thunderhead", 68)]
        [TestCase("Killing Veil", 69)]
        [TestCase("Quiet Blade", 70)]
        [TestCase("Second Shade", 71)]
        [TestCase("Iron Shackle", 72)]
        [TestCase("No Escape", 73)]
        [TestCase("Come Along", 74)]
        [TestCase("Public Execution", 75)]
        [TestCase("Line Breaker", 76)]
        [TestCase("Close Quarters", 77)]
        [TestCase("Crater", 78)]
        [TestCase("Aftershock", 79)]
        [TestCase("Scatter", 80)]
        [TestCase("Hero's Return", 81)]
        [TestCase("Ground Zero", 82)]
        [TestCase("Drop Zone", 83)]
        [TestCase("Encore", 84)]
        [TestCase("Crescendo", 85)]
        [TestCase("Full Card", 86)]
        [TestCase("Last Step", 87)]
        [TestCase("Needlework", 88)]
        [TestCase("Solo Turn", 89)]
        [TestCase("Long Roll", 90)]
        [TestCase("Forked Lightning", 91)]
        [TestCase("Conductor", 92)]
        [TestCase("Distant Thunder", 93)]
        [TestCase("Cloudburst", 94)]
        [TestCase("Afterclap", 95)]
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
            var far = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Deadeye.asset");
            var full = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Marksman.asset");
            var linger = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Sweep.asset");
            Assert.That(far.WeaponFilter, Is.EqualTo(WeaponOfferFilter.BowOnly));
            Assert.That(full.WeaponFilter, Is.EqualTo(WeaponOfferFilter.BowOnly));
            Assert.That(linger.WeaponFilter, Is.EqualTo(WeaponOfferFilter.MeleeOnly));
        }

        [Test]
        public void ConditionalMagnitudes_RequireTheirRule()
        {
            var nick = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Lacerate.asset");
            var edge = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Overcharge.asset");
            var retreat = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Disengage.asset");
            Assert.That(nick.RequiresBoon, Is.SameAs(
                AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                    "Assets/Runtime/Content/Boons/Relics/Hemorrhage.asset")));
            Assert.That(edge.RequiresBoon, Is.SameAs(
                AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                    "Assets/Runtime/Content/Boons/Relics/Mana Strike.asset")));
            Assert.That(retreat.RequiresVerb, Is.EqualTo(VerbLock.Backstep));
            Assert.That(nick.MaxStacks, Is.EqualTo(3));
        }
    }
}
