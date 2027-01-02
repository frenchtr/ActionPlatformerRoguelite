using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class FlickeringWaltzDeliveryTests
    {
        private const float Damage = 18f;
        private const float SideOffset = 1.2f;
        private const float StrikeInterval = 0.15f;
        private const float CameraBehind = -10f;
        private const float ViewShift = 4.5f;

        private static readonly Vector3EqualityComparer Comparer = new(0.001f);
        private static int nextLane;

        private readonly List<GameObject> spawned = new();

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
        }

        [Test]
        public void Cast_SplitsHitsNearestFirst_ThenRoundRobinsLivingFoes()
        {
            var rig = this.CreateRig(1);
            var near = this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));
            var far = this.CreateEnemy(rig.Origin + new Vector3(8f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(1));
            Assert.That(rig.Delivery.StruckTargetNames[0], Is.EqualTo("WaltzEnemy"));
            Assert.That(near.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(far.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Firing));

            this.Advance(rig, 1);
            Assert.That(far.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));

            this.Advance(rig, 1);
            Assert.That(near.Health.Current.Value, Is.EqualTo(100f - (Damage * 2f)).Within(0.001f));

            for (var i = 0; i < 7; i++)
            {
                this.Advance(rig, 1);
            }

            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(10));
            Assert.That(rig.Delivery.StrikePositions.Count, Is.EqualTo(10));
            Assert.That(near.Health.Current.Value, Is.EqualTo(100f - (Damage * 5f)).Within(0.001f));
            Assert.That(far.Health.Current.Value, Is.EqualTo(100f - (Damage * 5f)).Within(0.001f));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Blink_LandsOnFarSideOfNextEnemy_AndFacesIt()
        {
            var right = this.CreateRig(1);
            this.CreateEnemy(right.Origin + new Vector3(4f, 0f, 0f));
            this.CreateEnemy(right.Origin + new Vector3(8f, 0f, 0f));

            Assert.That(right.Ability.TryCast(), Is.True);
            Assert.That(
                right.Delivery.LastStrikePosition,
                Is.EqualTo(right.Origin + new Vector3(4f + SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(right.Owner.transform.position, Is.EqualTo(right.Delivery.LastStrikePosition).Using(Comparer));
            Assert.That(right.Movement.FacingSign, Is.EqualTo(-1));
            Assert.That(right.Delivery.LastBlinkFacingSign, Is.EqualTo(-1));

            this.Advance(right, 1);
            Assert.That(
                right.Delivery.LastStrikePosition,
                Is.EqualTo(right.Origin + new Vector3(8f + SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(right.Movement.FacingSign, Is.EqualTo(-1));

            this.Advance(right, 1);
            Assert.That(
                right.Delivery.LastStrikePosition,
                Is.EqualTo(right.Origin + new Vector3(4f - SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(right.Movement.FacingSign, Is.EqualTo(1));

            var left = this.CreateRig(-1);
            this.CreateEnemy(left.Origin + new Vector3(-4f, 0f, 0f));
            Assert.That(left.Ability.TryCast(), Is.True);
            Assert.That(
                left.Delivery.LastStrikePosition,
                Is.EqualTo(left.Origin + new Vector3(-4f - SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(left.Movement.FacingSign, Is.EqualTo(1));
        }

        [Test]
        public void Cast_KeepsBlinkDestinationsOnThePlayPlane()
        {
            var rig = this.CreateRig(1);
            this.CreateEnemy(rig.Origin + new Vector3(4f, 2f, 3f));

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(
                rig.Delivery.LastStrikePosition,
                Is.EqualTo(rig.Origin + new Vector3(4f + SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(rig.Owner.transform.position.y, Is.EqualTo(rig.Origin.y).Within(0.001f));
            Assert.That(rig.Owner.transform.position.z, Is.EqualTo(rig.Origin.z).Within(0.001f));
        }

        [Test]
        public void Cast_ReturnsToCastPosition_WhenChainEnds()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 3;
            this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(Vector3.Distance(rig.Owner.transform.position, rig.Origin), Is.GreaterThan(0.001f));

            this.Advance(rig, 2);

            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(3));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Movement.FacingSign, Is.EqualTo(1));
        }

        [Test]
        public void Cast_HitsOnScreenFoesBehind_AndIgnoresOffScreen()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 1;
            var behind = this.CreateEnemy(rig.Origin + new Vector3(-0.4f, 0f, 0f));
            var offScreen = this.CreateEnemy(rig.Origin + new Vector3(60f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(1));
            Assert.That(behind.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(offScreen.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(
                rig.Delivery.LastStrikePosition,
                Is.EqualTo(rig.Origin + new Vector3(-0.4f - SideOffset, 0f, 0f)).Using(Comparer));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Health.IsInvulnerable, Is.False);
        }

        [Test]
        public void Cast_SortsBothSidesNearestFirst()
        {
            var rig = this.CreateRig(1);
            var nearAhead = this.CreateEnemy(rig.Origin + new Vector3(0.3f, 0f, 0f));
            var nearBehind = this.CreateEnemy(rig.Origin + new Vector3(-0.4f, 0f, 0f));
            var farAhead = this.CreateEnemy(rig.Origin + new Vector3(8f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(nearAhead.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(nearBehind.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(farAhead.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            this.Advance(rig, 1);
            Assert.That(nearAhead.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(nearBehind.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(farAhead.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void Cast_WithNoLivingFoe_EndsWithoutBlink_AndSpendsOneCharge()
        {
            var rig = this.CreateRig(1);

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(0));
            Assert.That(rig.Charges.Charges, Is.EqualTo(2));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Health.IsInvulnerable, Is.False);
        }

        [Test]
        public void Cast_GrantsIFramesForTheChain_AndReleasesWhenChainEnds()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 3;
            this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Health.IsInvulnerable, Is.True);
            Assert.That(rig.Movement.MovementSuspended, Is.True);
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Firing));

            this.Advance(rig, 1);
            Assert.That(rig.Health.IsInvulnerable, Is.True);
            Assert.That(rig.Movement.MovementSuspended, Is.True);

            this.Advance(rig, 1);
            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(3));
            Assert.That(rig.Health.IsInvulnerable, Is.False);
            Assert.That(rig.Movement.MovementSuspended, Is.False);
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void KillDuringCast_GrantsACharge_AndChainEndsWhenNoLivingFoeRemains()
        {
            var rig = this.CreateRig(1);
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));
            enemy.Health.TakeDamage(null, 90f, null);

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(3));
            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(1));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Health.IsInvulnerable, Is.False);
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void KillDuringCreditWindow_GrantsACharge()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 1;
            var enemy = this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(enemy.Health.IsDead, Is.False);
            Assert.That(rig.Charges.Charges, Is.EqualTo(2));

            enemy.Health.TakeDamage(null, 100f, null);
            rig.Ability.Tick(0.01f);

            Assert.That(enemy.Health.IsDead, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(3));
        }

        [Test]
        public void KillDuringCast_ContinuesRoundRobinOnRemainingLivingFoes()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 4;
            var weak = this.CreateEnemy(rig.Origin + new Vector3(2f, 0f, 0f));
            var tough = this.CreateEnemy(rig.Origin + new Vector3(6f, 0f, 0f));
            weak.Health.TakeDamage(null, 90f, null);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(weak.Health.IsDead, Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(3));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Firing));

            this.Advance(rig, 3);

            Assert.That(rig.Delivery.PerformedStrikeCount, Is.EqualTo(4));
            Assert.That(tough.Health.Current.Value, Is.EqualTo(100f - (Damage * 3f)).Within(0.001f));
            Assert.That(rig.Charges.Charges, Is.EqualTo(3));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Cast_SpendsOneChargeAndMana_AndChargesGateTheNextCast()
        {
            var rig = this.CreateRig(1, maxCharges: 1);
            var near = this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));
            var far = this.CreateEnemy(rig.Origin + new Vector3(8f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Charges.Charges, Is.EqualTo(0));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(150f).Within(0.001f));
            Assert.That(rig.Ability.TryCast(), Is.False);

            for (var i = 0; i < 9; i++)
            {
                this.Advance(rig, 1);
            }

            Assert.That(near.Health.IsDead, Is.False);
            Assert.That(far.Health.IsDead, Is.False);
            Assert.That(rig.Charges.Charges, Is.EqualTo(0));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Ability.TryCast(), Is.False);
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(150f).Within(0.001f));
        }

        [Test]
        public void CancelMidChain_ReturnsToCastPosition_AndReleasesIFrames()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.StrikeCount = 3;
            this.CreateEnemy(rig.Origin + new Vector3(4f, 0f, 0f));

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Health.IsInvulnerable, Is.True);
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin + new Vector3(4f + SideOffset, 0f, 0f)).Using(Comparer));

            Assert.That(rig.Ability.Cancel(includeActive: true), Is.True);

            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Owner.transform.position, Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Movement.FacingSign, Is.EqualTo(1));
            Assert.That(rig.Movement.MovementSuspended, Is.False);
            Assert.That(rig.Health.IsInvulnerable, Is.False);
        }

        [Test]
        public void CatalogAsset_ListsFlickeringWaltz_WithChargesAndTunedValues()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.FlickeringWaltz, out var entry), Is.True);
            Assert.That(entry.DisplayName, Is.EqualTo("Flickering Waltz"));
            Assert.That(entry.Description, Is.EqualTo("Blink-strike a chain of on-screen foes, then return."));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);

            var prefab = entry.AbilityPrefab;
            Assert.That(prefab.GetComponent<FlickeringWaltzDelivery>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<KillCreditWindow>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<CooldownCost>(), Is.Null);
            Assert.That(prefab.GetComponent<InstantDelivery>(), Is.Null);
            Assert.That(prefab.GetComponent<FacingAim>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<ManaCost>().Amount, Is.EqualTo(50f).Within(0.001f));
            Assert.That(prefab.GetComponent<DamageEffect>().Damage, Is.EqualTo(Damage).Within(0.001f));
            var scaling = prefab.GetComponent<AbilityScaling>();
            Assert.That(scaling, Is.Not.Null);
            Assert.That(scaling.AttackPowerRatio, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(scaling.AbilityPowerRatio, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(scaling.AbilityPowerCountRatio, Is.EqualTo(0.02f).Within(0.001f));
            Assert.That(
                prefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.FlickeringWaltz));

            var charges = prefab.GetComponent<ChargeCost>();
            Assert.That(charges, Is.Not.Null);
            Assert.That(charges.MaxCharges, Is.EqualTo(3));
            Assert.That(charges.RechargeDuration, Is.EqualTo(8f).Within(0.001f));

            var delivery = prefab.GetComponent<FlickeringWaltzDelivery>();
            Assert.That(delivery.StrikeCount, Is.EqualTo(10));
            Assert.That(delivery.StrikeInterval, Is.EqualTo(StrikeInterval).Within(0.001f));
            Assert.That(delivery.SideOffset, Is.EqualTo(SideOffset).Within(0.001f));
            Assert.That(delivery.OnScreenEdgeMargin, Is.EqualTo(0.12f).Within(0.001f));
        }

        [Test]
        public void EquipFromCatalog_SpendsAChargeOnCast()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            var root = new GameObject("WaltzEquipCaster");
            this.spawned.Add(root);
            var bus = new SignalBus();
            var mana = root.AddComponent<ManaHost>().Init(bus, 200f);
            var caster = root.AddComponent<AbilityCasterModule>();

            Assert.That(
                SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.FlickeringWaltz),
                Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.FlickeringWaltz));
            Assert.That(
                caster.ActiveAbility.GetComponent<DamageEffect>().Damage,
                Is.EqualTo(Damage).Within(0.001f));

            var charges = caster.ActiveAbility.GetComponent<ChargeCost>();
            Assert.That(charges, Is.Not.Null);
            if (charges.Charges == 0)
            {
                typeof(ChargeCost)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(charges, null);
            }

            Assert.That(caster.TryCast(), Is.True);
            Assert.That(charges.Charges, Is.EqualTo(2));
            Assert.That(mana.Current.Value, Is.EqualTo(150f).Within(0.001f));
        }

        private void Advance(Rig rig, int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                rig.Ability.Tick(StrikeInterval + 0.0001f);
            }
        }

        private Rig CreateRig(int facingSign, int maxCharges = 3)
        {
            var lane = nextLane++;
            var origin = new Vector3(5000f + (lane * 200f), 0f, 0f);
            var owner = new GameObject($"FlickeringWaltzOwner{lane}");
            owner.transform.position = origin;
            this.spawned.Add(owner);

            var health = owner.AddComponent<HealthBehaviour>();
            InvokeAwake(health);
            var movement = owner.AddComponent<CharacterMovementController>();
            var facing = owner.AddComponent<FacingStub>();
            facing.FacingSign = facingSign;

            var bus = new SignalBus();
            var manaHost = owner.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 200f);
            var caster = owner.AddComponent<AbilityCasterModule>();

            var abilityGo = new GameObject("FlickeringWaltz");
            abilityGo.transform.SetParent(owner.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var charges = abilityGo.AddComponent<ChargeCost>();
            charges.Configure(maxCharges, 8f);
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 50f;
            var aim = abilityGo.AddComponent<FacingAim>();
            aim.HeightOffset = 1f;
            var delivery = abilityGo.AddComponent<FlickeringWaltzDelivery>();
            abilityGo.AddComponent<KillCreditWindow>();
            var damage = abilityGo.AddComponent<DamageEffect>();
            damage.Damage = Damage;

            var cameraGo = new GameObject($"FlickeringWaltzCamera{lane}");
            this.spawned.Add(cameraGo);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            cameraGo.transform.position = origin + new Vector3(facingSign * ViewShift, 1f, CameraBehind);
            cameraGo.transform.rotation = Quaternion.identity;
            delivery.ViewCamera = camera;

            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            return new Rig
            {
                Owner = owner,
                Origin = origin,
                Ability = ability,
                Delivery = delivery,
                Charges = charges,
                Mana = mana,
                Health = health,
                Movement = movement,
                Facing = facing,
            };
        }

        private HealthBehaviour CreateEnemy(Vector3 position)
        {
            var go = new GameObject("WaltzEnemy");
            this.spawned.Add(go);
            go.transform.position = position;
            var health = go.AddComponent<HealthBehaviour>();
            InvokeAwake(health);
            var death = go.AddComponent<EnemyDeath>();
            death.enabled = false;
            return health;
        }

        private static void InvokeAwake(HealthBehaviour health)
        {
            if (health.Health != null)
            {
                return;
            }

            typeof(HealthBehaviour)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(health, null);
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public Vector3 Origin;
            public Ability Ability;
            public FlickeringWaltzDelivery Delivery;
            public ChargeCost Charges;
            public Mana Mana;
            public HealthBehaviour Health;
            public CharacterMovementController Movement;
            public FacingStub Facing;
        }

        private sealed class FacingStub : MonoBehaviour, IAbilityFacing
        {
            public int FacingSign { get; set; } = 1;
        }

        private sealed class ManaHost : MonoBehaviour, IHasMana
        {
            public Mana Mana { get; private set; }

            IMana IHasMana.Mana => this.Mana;

            public Mana Init(ISignalBus signalBus, float maximum)
            {
                this.Mana = new Mana(this, signalBus, maximum);
                return this.Mana;
            }

            private void OnDestroy()
            {
                this.Mana?.Dispose();
            }
        }
    }
}
