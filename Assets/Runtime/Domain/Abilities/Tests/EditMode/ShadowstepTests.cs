using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ShadowstepTests
    {
        private const int MaxCharges = 2;
        private const float RechargeDuration = 8f;
        private const float ManaAmount = 75f;
        private const float StartingMana = 100f;
        private const float BehinOffset = 1.25f;
        private const float EdgeMargin = 0.12f;
        private const float WeaponDamage = 14f;
        private const float BackstabStrikeDamage = WeaponDamage * BackstabDamage.DefaultMultiplier;

        private static readonly Vector3EqualityComparer Comparer = new(0.001f);
        private static int nextLane;

        private readonly System.Collections.Generic.List<GameObject> spawned = new();
        private readonly System.Collections.Generic.List<ConditionTemplate> templates = new();
        private ScriptableSignalBus bus;

        [TearDown]
        public void TearDown()
        {
            for (var i = this.spawned.Count - 1; i >= 0; i--)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();

            for (var i = this.templates.Count - 1; i >= 0; i--)
            {
                if (this.templates[i] != null)
                {
                    Object.DestroyImmediate(this.templates[i]);
                }
            }

            this.templates.Clear();

            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
                this.bus = null;
            }
        }

        [Test]
        public void StageOne_Cast_CloaksPlayer_AndHidesFromEnemies()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Delivery.IsCloaked, Is.True);
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(1));
            Assert.That(rig.Hiding.IsHiddenFromEnemies, Is.True);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Strike));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void StageOne_CloaksWithNoMana()
        {
            var rig = this.CreateRig(1);
            rig.Mana.Spend(null, StartingMana);

            Assert.That(rig.Mana.Current.Value, Is.EqualTo(0f).Within(0.001f));
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void StageTwo_WithoutAValidEnemy_DoesNothing()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));

            Assert.That(rig.Ability.TryCast(), Is.False);

            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));
            Assert.That(rig.Delivery.MissCount, Is.EqualTo(0));
            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(0));
            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Strike));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(1));
            Assert.That(rig.Hiding.IsHiddenFromEnemies, Is.True);
        }

        [Test]
        public void StageTwo_IgnoresEnemiesBehindThePlayer()
        {
            var rig = this.CreateRig(1);
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(-3f, 0f, 0f));
            rig.Delivery.ViewCamera = rig.Camera;
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.False);

            Assert.That(rig.Delivery.MissCount, Is.EqualTo(0));
            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void StageTwo_PicksNearestOnScreenEnemy_IncludingScreenEdgeMargin()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var farther = this.CreateEnemy(rig.Origin + new Vector3(6f, 0f, 0f));
            var nearer = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            var offScreen = this.CreateEnemy(rig.Origin + new Vector3(13f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.LastMarkedTarget, Is.SameAs(nearer));
            Assert.That(nearer.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
            Assert.That(farther.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(offScreen.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void StageTwo_BlinkAppearsBehindMarkedEnemy_OnThePlayPlane()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 1.5f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            var expected = new Vector3(
                enemy.transform.position.x - BehinOffset,
                rig.Origin.y,
                rig.Origin.z);
            Assert.That(rig.Delivery.LastBlinkDestination, Is.EqualTo(expected).Using(Comparer));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(expected).Using(Comparer));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
        }

        [Test]
        public void StageTwo_BlinkAppearsBehindEnemyFacing_WhenEnemyFacesLeft()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f), facingSign: -1);
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            var expected = new Vector3(
                enemy.transform.position.x + BehinOffset,
                rig.Origin.y,
                rig.Origin.z);
            Assert.That(rig.Owner.transform.position, Is.EqualTo(expected).Using(Comparer));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
        }

        [Test]
        public void StageTwo_BlinkLandsOnFarSide_WhenFacingLeft()
        {
            var rig = this.CreateRig(-1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(-3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            var expected = new Vector3(
                enemy.transform.position.x - BehinOffset,
                rig.Origin.y,
                rig.Origin.z);
            Assert.That(rig.Owner.transform.position, Is.EqualTo(expected).Using(Comparer));
            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(1));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
        }

        [Test]
        public void StageTwo_AfterSpendingTheLastCharge_StillStrikes()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Cost.BreakCloak();
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(0));
            Assert.That(rig.Cost.IsCloaked, Is.True);

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(1));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
            Assert.That(rig.Charges.Charges, Is.EqualTo(0));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana - ManaAmount).Within(0.001f));
            Assert.That(rig.Cost.IsCloaked, Is.False);
            Assert.That(rig.Ability.TryCast(), Is.False);
        }

        [Test]
        public void StageTwo_SpendsMana_AndDoesNotSpendACharge()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana).Within(0.001f));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(1));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(StartingMana - ManaAmount).Within(0.001f));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Cost.IsCloaked, Is.False);
        }

        [Test]
        public void StageTwo_WithoutEnoughMana_KeepsCloak()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Mana.Spend(null, StartingMana);

            Assert.That(rig.Ability.TryCast(), Is.False);

            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(0));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Strike));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void ConvertedHealthCost_StageOneSpendsNoHealth_StageTwoSpendsHealth()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();
            rig.Ability.ConvertManaCostToHealthCost();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.OwnerHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(rig.Cost.IsCloaked, Is.True);

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.StrikeCount, Is.EqualTo(1));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
            Assert.That(rig.OwnerHealth.Health.Current.Value, Is.EqualTo(100f - ManaAmount).Within(0.001f));
            Assert.That(rig.Cost.IsCloaked, Is.False);
        }

        [Test]
        public void StageTwo_KillDuringCreditWindow_GrantsACharge()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(enemy.Health.IsDead, Is.False);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(CountNamed(rig.Bank, "Kill Credit"), Is.EqualTo(1));

            enemy.Health.TakeDamage(null, 100f, null);
            rig.Ability.Tick(0.01f);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges));
            Assert.That(CountNamed(rig.Bank, "Kill Credit"), Is.EqualTo(0));
        }

        [Test]
        public void StageTwo_KillAfterCreditWindow_DoesNotGrantACharge()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));

            rig.Ability.Tick(KillCreditWindow.DefaultDuration + 0.01f);
            enemy.Health.TakeDamage(null, 100f, null);
            rig.Ability.Tick(0.01f);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
        }

        [Test]
        public void KillCreditAsset_IsHiddenAndShortLived()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(
                "Assets/Runtime/Content/Conditions/Templates/Kill Credit.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Kill Credit"));
            Assert.That(template.DisplayName, Is.EqualTo("Kill Credit"));
            Assert.That(template.Hidden, Is.True);
            Assert.That(template.Duration, Is.EqualTo(KillCreditWindow.DefaultDuration).Within(0.001f));
            Assert.That(template.PersistsUntilRemoved, Is.False);
        }

        [Test]
        public void StageTwo_StrikeKill_GrantsACharge()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            enemy.Health.TakeDamage(null, 90f, null);
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.False);
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(0));
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Cloak));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges));
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);
        }

        [Test]
        public void KillingVeil_StrikeKill_Recloaks()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var rules = rig.Owner.AddComponent<BoonRulesBehaviour>();
            rules.Grant(BoonRuleId.KillingVeil, 0f, 0f);
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            enemy.Health.TakeDamage(null, 90f, null);
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges));
        }

        [Test]
        public void QuietBlade_Strike_KeepsTheCloak()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            var rules = rig.Owner.AddComponent<BoonRulesBehaviour>();
            rules.Grant(BoonRuleId.QuietBlade, 0f, 0f);
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - BackstabStrikeDamage).Within(0.001f));
            Assert.That(rig.Cost.IsCloaked, Is.True);
        }

        [Test]
        public void SecondShade_AddsACharge()
        {
            var rig = this.CreateRig(1);
            var rules = rig.Owner.AddComponent<BoonRulesBehaviour>();
            rules.Grant(BoonRuleId.SecondShade, 0f, 0f);
            Assert.That(rig.Charges.MaxCharges, Is.EqualTo(MaxCharges + 1));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges + 1));
        }

        [Test]
        public void StageTwo_Strike_BreaksCloak_AndReturnsToStageOne()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.ViewCamera = rig.Camera;
            this.CreateEnemy(rig.Origin + new Vector3(3f, 0f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Cost.IsCloaked, Is.False);
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(0));
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Cloak));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);
        }

        [Test]
        public void TakingDamage_BreaksCloak_AndReturnsToStageOne()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);

            rig.OwnerHealth.Health.TakeDamage(null, 10f, null);
            rig.Ability.Tick(0.01f);

            Assert.That(rig.Cost.IsCloaked, Is.False);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Cloak));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
        }

        [Test]
        public void LandingAHit_BreaksCloak_AndReturnsToStageOne()
        {
            var rig = this.CreateRig(1);
            var weapon = rig.Owner.AddComponent<WeaponModule>();
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(2f, 0f, 0f), rig.Bus);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);

            enemy.Health.TakeDamage(weapon, 10f, null);

            Assert.That(rig.Cost.IsCloaked, Is.False);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Cloak));
            Assert.That(rig.Charges.Charges, Is.EqualTo(MaxCharges - 1));
        }

        [Test]
        public void WeaponAttackWithoutAHit_KeepsCloak()
        {
            var rig = this.CreateRig(1);
            var weaponGo = new GameObject("ShadowstepWeapon");
            weaponGo.transform.SetParent(rig.Owner.transform, false);
            this.spawned.Add(weaponGo);
            var weaponAbility = weaponGo.AddComponent<Ability>();
            weaponGo.AddComponent<PressTrigger>();
            rig.Owner.AddComponent<WeaponModule>();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(weaponAbility.TryCast(), Is.True);

            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Cost.StageIndex, Is.EqualTo(ShadowstepStages.Strike));
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(1));
            Assert.That(rig.Hiding.IsHiddenFromEnemies, Is.True);
        }

        [Test]
        public void StageOne_SpendsCharges_AndEmptyChargesBlockCloak()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Cost.BreakCloak();
            Assert.That(rig.Charges.Charges, Is.EqualTo(1));
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(0));
            rig.Cost.BreakCloak();
            Assert.That(rig.Ability.TryCast(), Is.False);

            rig.Ability.Tick(RechargeDuration);

            Assert.That(rig.Charges.Charges, Is.EqualTo(1));
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Cost.IsCloaked, Is.True);
        }

        [Test]
        public void CloakedPlayer_IsHiddenFromEnemyPlayerTargetSensor()
        {
            var rig = this.CreateRig(1);
            var sensorObject = new GameObject("ShadowstepTargetSensor");
            this.spawned.Add(sensorObject);
            sensorObject.transform.position = rig.Origin + new Vector3(4f, 0f, 0f);
            var sensor = sensorObject.AddComponent<PlayerTargetSensor>();
            sensor.SetPlayerTarget(rig.Owner.transform);

            sensor.Refresh();
            Assert.That(sensor.DistanceToPlayer, Is.EqualTo(4f).Within(0.001f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            sensor.Refresh();
            Assert.That(sensor.DistanceToPlayer, Is.EqualTo(999f).Within(0.001f));

            rig.Cost.BreakCloak();
            sensor.Refresh();
            Assert.That(sensor.DistanceToPlayer, Is.EqualTo(4f).Within(0.001f));
        }

        [Test]
        public void CatalogAsset_ListsShadowstep()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Shadowstep, out var entry), Is.True);
            Assert.That(entry.DisplayName, Is.EqualTo("Shadowstep"));
            Assert.That(entry.Description, Is.EqualTo("Cloak, then blink behind a marked foe and weapon-attack."));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<FacingAim>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ManaCost>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ManaCost>().Amount, Is.EqualTo(ManaAmount).Within(0.001f));
            Assert.That(entry.AbilityPrefab.GetComponent<ShadowstepStageCost>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ShadowstepDelivery>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<KillCreditWindow>(), Is.Not.Null);
            Assert.That(
                entry.AbilityPrefab.GetComponent<KillCreditWindow>().Template,
                Is.Not.Null);
            Assert.That(
                entry.AbilityPrefab.GetComponent<KillCreditWindow>().Template.Hidden,
                Is.True);
            Assert.That(entry.AbilityPrefab.GetComponent<ShadowstepDelivery>(), Is.InstanceOf<IAbilityCondition>());
            Assert.That(entry.AbilityPrefab.GetComponent<ShadowstepCamoVisual>(), Is.Not.Null);
            Assert.That(
                entry.AbilityPrefab.GetComponent<ShadowstepCamoVisual>().CloakMaterial,
                Is.Not.Null);
            var charges = entry.AbilityPrefab.GetComponent<ChargeCost>();
            Assert.That(charges, Is.Not.Null);
            Assert.That(charges.MaxCharges, Is.EqualTo(MaxCharges));
            Assert.That(charges.RechargeDuration, Is.EqualTo(RechargeDuration).Within(0.001f));
            var delivery = entry.AbilityPrefab.GetComponent<ShadowstepDelivery>();
            Assert.That(delivery.ScreenEdgeMargin, Is.EqualTo(EdgeMargin).Within(0.001f));
            Assert.That(delivery.BehindOffset, Is.EqualTo(BehinOffset).Within(0.001f));
            Assert.That(
                entry.AbilityPrefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.Shadowstep));
            Assert.That(entry.Icon, Is.Not.Null);
            Assert.That(entry.StageTwoIcon, Is.Not.Null);
            Assert.That(entry.StageTwoIcon, Is.Not.SameAs(entry.Icon));
            Assert.That(
                AssetDatabase.GetAssetPath(entry.Icon),
                Is.EqualTo("Assets/ThirdParty/5000FantasyIcons/SkillsIcons/Skillicons/Skill_standart/Assassinskill_02_shadows.png"));
            Assert.That(
                entry.AbilityPrefab.GetComponent<ShadowstepStageCost>().InvisibilityTemplate,
                Is.Not.Null);
            Assert.That(
                entry.AbilityPrefab.GetComponent<ShadowstepStageCost>().InvisibilityTemplate.DisplayName,
                Is.EqualTo("Invisibility"));
        }

        [Test]
        public void StageOne_AppliesInvisibility_AndBreakRemovesIt()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(0));
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(1));
            Assert.That(rig.Hiding.IsHiddenFromEnemies, Is.True);

            rig.Cost.BreakCloak();

            Assert.That(rig.Bank.Count(rig.Cost.InvisibilityTemplate), Is.EqualTo(0));
            Assert.That(rig.Hiding.IsHiddenFromEnemies, Is.False);
        }

        [Test]
        public void InvisibilityAsset_UsesTheInvisibilityIcon()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(
                "Assets/Runtime/Content/Conditions/Templates/Invisibility.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Invisibility"));
            Assert.That(template.DisplayName, Is.EqualTo("Invisibility"));
            Assert.That(template.PersistsUntilRemoved, Is.True);
            Assert.That(template.Hidden, Is.False);
            Assert.That(template.Icon, Is.Not.Null);
            Assert.That(
                AssetDatabase.GetAssetPath(template.Icon),
                Is.EqualTo("Assets/ThirdParty/5000FantasyIcons/SkillsIcons/SkilliconsVol2/Skill_standart/skill_56_invisibility.png"));
        }

        [Test]
        public void CatalogAsset_AssignsAnIconToEveryAbility()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Entries, Is.Not.Empty);
            for (var i = 0; i < catalog.Entries.Count; i++)
            {
                var entry = catalog.Entries[i];
                Assert.That(entry, Is.Not.Null);
                Assert.That(entry.Icon, Is.Not.Null, entry.Id);
            }
        }

        private Rig CreateRig(int facingSign)
        {
            var lane = nextLane++;
            var origin = new Vector3(9000f + (lane * 80f), 0f, 0f);
            var owner = new GameObject($"ShadowstepOwner{lane}");
            owner.SetActive(false);
            owner.transform.position = origin;
            this.spawned.Add(owner);

            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var health = owner.AddComponent<HealthBehaviour>();
            SetField(health, "signalBus", this.bus);
            InvokePrivate(health, "Awake");

            var facing = owner.AddComponent<FacingStub>();
            facing.FacingSign = facingSign;
            var caster = owner.AddComponent<AbilityCasterModule>();
            SetField(caster, "signalBus", this.bus);
            var bank = owner.AddComponent<ConditionBank>();
            SetField(bank, "signalBus", this.bus);
            var hiding = owner.AddComponent<InvisibilityHiding>();
            var invisibility = ConditionTemplate.CreateRuntime(
                "Invisibility",
                0f,
                1,
                true,
                ConditionIncomingMitigation.None);
            SetField(hiding, "invisibilityTemplate", invisibility);
            this.templates.Add(invisibility);

            var manaBehaviour = owner.AddComponent<ManaBehaviour>();
            SetField(manaBehaviour, "signalBus", this.bus);
            InvokePrivate(manaBehaviour, "Awake");
            var mana = manaBehaviour.Mana;

            var abilityGo = new GameObject("Shadowstep");
            abilityGo.transform.SetParent(owner.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var aim = abilityGo.AddComponent<FacingAim>();
            aim.HeightOffset = 1f;
            abilityGo.AddComponent<ManaCost>().Amount = ManaAmount;

            var charges = abilityGo.AddComponent<ChargeCost>();
            charges.Configure(MaxCharges, RechargeDuration);
            var cost = abilityGo.AddComponent<ShadowstepStageCost>();
            cost.InvisibilityTemplate = invisibility;
            var delivery = abilityGo.AddComponent<ShadowstepDelivery>();
            delivery.StageCost = cost;
            delivery.ScreenEdgeMargin = EdgeMargin;
            delivery.BehindOffset = BehinOffset;
            delivery.FallbackWeaponDamage = WeaponDamage;
            abilityGo.AddComponent<SignatureAbilityIdentity>().Assign(SignatureAbilityIds.Shadowstep);
            abilityGo.AddComponent<KillCreditWindow>();

            owner.SetActive(true);
            ability.BindCaster(caster);

            var camera = this.CreateCamera(origin);
            Physics.SyncTransforms();

            return new Rig
            {
                Owner = owner,
                OwnerHealth = health,
                Origin = origin,
                Ability = ability,
                Caster = caster,
                Cost = cost,
                Charges = charges,
                Delivery = delivery,
                Facing = facing,
                Camera = camera,
                Bus = this.bus,
                Mana = mana,
                Bank = bank,
                Hiding = hiding,
            };
        }

        private Camera CreateCamera(Vector3 origin)
        {
            var cameraObject = new GameObject("ShadowstepCamera");
            this.spawned.Add(cameraObject);
            cameraObject.transform.position = origin + new Vector3(0f, 1f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 16f / 9f;
            return camera;
        }

        private HealthBehaviour CreateEnemy(Vector3 position, ISignalBus bus = null, int? facingSign = null)
        {
            var enemy = new GameObject("ShadowstepEnemy");
            this.spawned.Add(enemy);
            enemy.transform.position = position;
            var health = enemy.AddComponent<HealthBehaviour>();
            if (bus != null)
            {
                SetField(health, "signalBus", bus);
            }

            InvokePrivate(health, "Awake");
            if (facingSign.HasValue)
            {
                var movement = enemy.AddComponent<CharacterMovementController>();
                movement.SetFacingSign(facingSign.Value);
            }

            return health;
        }

        private static void SetField(object target, string field, object value)
        {
            target.GetType()
                .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(target, null);
        }

        private static int CountNamed(ConditionBank bank, string displayName)
        {
            var count = 0;
            var conditions = bank.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var template = conditions[i]?.Template;
                if (template != null && template.DisplayName == displayName)
                {
                    count++;
                }
            }

            return count;
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public HealthBehaviour OwnerHealth;
            public Vector3 Origin;
            public Ability Ability;
            public AbilityCasterModule Caster;
            public ShadowstepStageCost Cost;
            public ChargeCost Charges;
            public ShadowstepDelivery Delivery;
            public FacingStub Facing;
            public Camera Camera;
            public ISignalBus Bus;
            public Mana Mana;
            public ConditionBank Bank;
            public InvisibilityHiding Hiding;
        }

        private sealed class FacingStub : MonoBehaviour, IAbilityFacing
        {
            public int FacingSign { get; set; } = 1;
        }
    }
}
