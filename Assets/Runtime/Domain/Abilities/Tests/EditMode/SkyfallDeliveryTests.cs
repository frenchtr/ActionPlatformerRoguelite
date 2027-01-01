using System.Collections.Generic;
using System.Reflection;
using KinematicCharacterController;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SkyfallDeliveryTests
    {
        private const float Damage = 55f;
        private const float KnockDistance = 3.2f;
        private const float KnockTime = 0.62f;
        private const float KnockHeight = 1.45f;
        private const float ArenaHalfWidth = 10f;
        private const float ArenaEdgePadding = 0.5f;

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
            DestroyNamed("SkyfallMarkAnchor");
            DestroyNamed("SkyfallLandingMark");
            DestroyNamed("SkyfallPulseSphere");
        }

        [Test]
        public void Cast_GrantsIFrames_HidesPlayer_AndSuspendsControlAndCollision()
        {
            var rig = this.CreateRig();

            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Leap));
            Assert.That(rig.Delivery.IsPlayerHidden, Is.False);
            Assert.That(rig.BodyRenderer.enabled, Is.True);
            Assert.That(rig.Health.Health.IsInvulnerable, Is.True);
            Assert.That(rig.Movement.MovementSuspended, Is.True);
            Assert.That(rig.Movement.CollisionSuspended, Is.True);
            Assert.That(rig.Delivery.IsControlLocked, Is.True);
            Assert.That(rig.Delivery.IsCollisionLocked, Is.True);
            Assert.That(rig.Camera.FollowTarget, Is.Not.Null);
            Assert.That(
                rig.Camera.FollowTarget.position,
                Is.EqualTo(rig.Origin).Using(Comparer));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Firing));
        }

        [Test]
        public void Leap_CarriesPlayerTowardTheMarkWhileRising()
        {
            var rig = this.CreateRig();
            Assert.That(rig.Ability.TryCast(), Is.True);

            Tick(rig, rig.Delivery.LeapDuration * 0.5f);

            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Leap));
            Assert.That(
                rig.Owner.transform.position.x,
                Is.EqualTo(rig.Origin.x + (rig.Delivery.MarkLeadDistance * 0.5f)).Within(0.001f));
            Assert.That(rig.Owner.transform.position.y, Is.GreaterThan(rig.Origin.y));
        }

        [Test]
        public void Aim_SlidesMarkWithLeftAndRight_ClampedInsideArena_AndCameraFollowsMark()
        {
            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 10f;
            Assert.That(rig.Ability.TryCast(), Is.True);

            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Aim));
            Assert.That(rig.Delivery.HasActiveMark, Is.True);
            Assert.That(rig.Delivery.IsPlayerHidden, Is.True);
            Assert.That(
                rig.Delivery.MarkPosition.x,
                Is.EqualTo(rig.Origin.x + rig.Delivery.MarkLeadDistance).Within(0.001f));

            var startX = rig.Delivery.MarkPosition.x;
            Tick(rig, 0.25f, 1f);
            Assert.That(rig.Delivery.MarkPosition.x, Is.EqualTo(startX + 3f).Within(0.001f));
            Assert.That(
                rig.Camera.FollowTarget.position,
                Is.EqualTo(rig.Delivery.MarkPosition).Using(Comparer));

            Tick(rig, 2f, 1f);
            Assert.That(rig.Delivery.MarkPosition.x, Is.EqualTo(rig.Delivery.ArenaMaxX).Within(0.001f));
            Assert.That(
                rig.Delivery.ArenaMaxX,
                Is.EqualTo(rig.Origin.x + ArenaHalfWidth - ArenaEdgePadding).Within(0.001f));

            Tick(rig, 5f, -1f);
            Assert.That(rig.Delivery.MarkPosition.x, Is.EqualTo(rig.Delivery.ArenaMinX).Within(0.001f));
            Assert.That(
                rig.Delivery.ArenaMinX,
                Is.EqualTo(rig.Origin.x - ArenaHalfWidth + ArenaEdgePadding).Within(0.001f));
            Assert.That(
                rig.Camera.FollowTarget.position,
                Is.EqualTo(rig.Delivery.MarkPosition).Using(Comparer));
        }

        [Test]
        public void Plunge_AcceleratesExponentially_AndLandsOnTheMarkWithCameraRestored()
        {
            var linear = 72f * 0.05f;
            var d1 = SkyfallPlunge.Distance(0.05f, 72f, 28f);
            var d2 = SkyfallPlunge.Distance(0.1f, 72f, 28f);
            Assert.That(d1, Is.GreaterThan(linear));
            Assert.That(d2 / d1, Is.GreaterThan(2f));
            Assert.That(SkyfallPlunge.HasLanded(8f, 0.05f, 72f, 28f), Is.False);
            Assert.That(SkyfallPlunge.HasLanded(8f, 0.2f, 72f, 28f), Is.True);

            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 0.5f;
            Assert.That(rig.Ability.TryCast(), Is.True);

            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Aim));

            Tick(rig, 0.5f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Plunge));
            Assert.That(rig.Delivery.HasActiveMark, Is.True);
            Assert.That(rig.Delivery.IsPlayerHidden, Is.False);
            Assert.That(rig.BodyRenderer.enabled, Is.True);
            Assert.That(
                rig.Owner.transform.position.y,
                Is.EqualTo(rig.Delivery.MarkPosition.y + rig.Delivery.PlungeHeight).Within(0.001f));

            Tick(rig, 0.05f);
            var midY = rig.Owner.transform.position.y;
            Assert.That(midY, Is.LessThan(rig.Delivery.MarkPosition.y + rig.Delivery.PlungeHeight));
            Assert.That(midY, Is.GreaterThan(rig.Delivery.MarkPosition.y));

            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));
            Assert.That(rig.Delivery.HasActiveMark, Is.False);
            Assert.That(
                rig.Owner.transform.position,
                Is.EqualTo(rig.Delivery.MarkPosition).Using(Comparer));
            Assert.That(rig.Camera.RestoreCount, Is.EqualTo(1));
            Assert.That(rig.Camera.KickCount, Is.EqualTo(1));
        }

        [Test]
        public void Impact_DamagesFoesInRadius_AndLaunchesThemAwayOnSlowerArc()
        {
            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 0f;
            var landX = rig.Origin.x + 2f;
            var enemy = this.CreateEnemy(new Vector3(landX + 1.5f, 1f, 0f));
            var farEnemy = this.CreateEnemy(new Vector3(landX + 6f, 1f, 0f));
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Plunge));

            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));
            Assert.That(rig.Delivery.ImpactSerial, Is.EqualTo(1));
            Assert.That(enemy.Health.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(farEnemy.Health.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            var receiver = enemy.GameObject.GetComponent<SkyfallKnockbackReceiver>();
            Assert.That(receiver, Is.Not.Null);
            Assert.That(receiver.IsRunning, Is.True);
            Assert.That(receiver.Duration, Is.EqualTo(KnockTime).Within(0.001f));

            var start = enemy.GameObject.transform.position;
            receiver.Tick(KnockTime * 0.5f);
            Assert.That(enemy.GameObject.transform.position.x, Is.GreaterThan(start.x));
            Assert.That(enemy.GameObject.transform.position.y, Is.GreaterThan(start.y));
            Assert.That(
                enemy.GameObject.transform.position.z,
                Is.EqualTo(start.z).Within(0.001f));

            receiver.Tick(KnockTime);
            Assert.That(receiver.IsRunning, Is.False);
            Assert.That(
                enemy.GameObject.transform.position.x,
                Is.EqualTo(start.x + KnockDistance).Within(0.001f));
            Assert.That(
                enemy.GameObject.transform.position.y,
                Is.EqualTo(start.y).Within(0.001f));
        }

        [Test]
        public void ControlAndCollision_ReturnOnlyAfterGroundedLandPoseFinishes()
        {
            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 0f;
            Assert.That(rig.Ability.TryCast(), Is.True);
            Tick(rig, 0.2f);
            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));

            Assert.That(rig.Movement.MovementSuspended, Is.True);
            Assert.That(rig.Movement.CollisionSuspended, Is.True);
            Assert.That(rig.Delivery.IsControlLocked, Is.True);

            Tick(rig, 0.21f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));
            Assert.That(rig.Movement.MovementSuspended, Is.True);

            Tick(rig, 0.02f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Idle));
            Assert.That(rig.Movement.MovementSuspended, Is.False);
            Assert.That(rig.Movement.CollisionSuspended, Is.False);
            Assert.That(rig.Delivery.IsControlLocked, Is.False);
            Assert.That(rig.Health.Health.IsInvulnerable, Is.False);
            Assert.That(rig.BodyRenderer.enabled, Is.True);
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [TestCase(SkyfallPhase.Aim)]
        [TestCase(SkyfallPhase.Plunge)]
        public void Interrupt_RestoresMarksCameraVisualsIFramesAndCollision(SkyfallPhase interruptPhase)
        {
            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 0.5f;
            Assert.That(rig.Ability.TryCast(), Is.True);
            Tick(rig, 0.2f);
            if (interruptPhase == SkyfallPhase.Plunge)
            {
                Tick(rig, 0.5f);
            }

            Assert.That(rig.Delivery.Phase, Is.EqualTo(interruptPhase));
            Assert.That(rig.Delivery.HasActiveMark, Is.True);
            Assert.That(rig.Health.Health.IsInvulnerable, Is.True);

            Assert.That(rig.Ability.Cancel(includeActive: true), Is.True);

            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Idle));
            Assert.That(rig.Delivery.HasActiveMark, Is.False);
            Assert.That(rig.Delivery.IsPlayerHidden, Is.False);
            Assert.That(rig.BodyRenderer.enabled, Is.True);
            Assert.That(rig.Health.Health.IsInvulnerable, Is.False);
            Assert.That(rig.Movement.MovementSuspended, Is.False);
            Assert.That(rig.Movement.CollisionSuspended, Is.False);
            Assert.That(rig.Delivery.IsControlLocked, Is.False);
            Assert.That(rig.Camera.RestoreCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(rig.Camera.FollowTarget, Is.Null);
            Assert.That(GameObject.Find("SkyfallMarkAnchor"), Is.Null);
        }

        [Test]
        public void Movement_StaysOnTheXYPlayPlane_AcrossAimPlungeAndLanding()
        {
            var rig = this.CreateRig();
            rig.Delivery.AimDuration = 0.3f;
            var planeZ = rig.Origin.z;
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.MarkPosition.z, Is.EqualTo(planeZ).Within(0.001f));

            Tick(rig, 0.2f, 1f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Aim));
            Assert.That(rig.Delivery.MarkPosition.z, Is.EqualTo(planeZ).Within(0.001f));

            Tick(rig, 0.3f, -1f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Plunge));
            Assert.That(rig.Owner.transform.position.z, Is.EqualTo(planeZ).Within(0.001f));

            Tick(rig, 0.2f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));
            Assert.That(rig.Owner.transform.position.z, Is.EqualTo(planeZ).Within(0.001f));
        }

        [Test]
        public void Cast_ThenMotorUpdates_AdvanceSkyfallAndRestoreControl()
        {
            var rig = this.CreateRig();
            var motor = rig.Owner.GetComponent<KinematicCharacterMotor>()
                ?? rig.Owner.AddComponent<KinematicCharacterMotor>();
            var caster = rig.Owner.GetComponent<AbilityCasterModule>();
            InvokeAwake(motor);
            InvokeAwake(rig.Movement);
            caster.AdoptAbility(rig.Ability);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Leap));
            Assert.That(rig.Movement.MovementSuspended, Is.True);
            Assert.That(caster.ActiveAbility, Is.EqualTo(rig.Ability));

            StepMotor(rig, 0.2f);
            Assert.That(
                rig.Delivery.Phase,
                Is.EqualTo(SkyfallPhase.Aim),
                "Skyfall must keep ticking after the motor suspends movement.");
            Assert.That(rig.Delivery.HasActiveMark, Is.True);
            Assert.That(rig.Delivery.IsPlayerHidden, Is.True);

            StepMotor(rig, 1f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Plunge));
            Assert.That(rig.Delivery.IsPlayerHidden, Is.False);

            StepMotor(rig, 0.25f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Land));

            StepMotor(rig, 0.7f);
            Assert.That(rig.Delivery.Phase, Is.EqualTo(SkyfallPhase.Idle));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(rig.Movement.MovementSuspended, Is.False);
            Assert.That(rig.Movement.CollisionSuspended, Is.False);
            Assert.That(rig.Health.Health.IsInvulnerable, Is.False);
            Assert.That(rig.BodyRenderer.enabled, Is.True);
            Assert.That(rig.Delivery.IsPlayerHidden, Is.False);
        }

        [Test]
        public void CharacterMovementController_SuspensionStopsVelocityAndCollisions()
        {
            var host = new GameObject("SkyfallMovementHost");
            var wall = new GameObject("SkyfallWall");
            this.spawned.Add(host);
            this.spawned.Add(wall);
            var controller = host.AddComponent<CharacterMovementController>();
            var wallCollider = wall.AddComponent<BoxCollider>();

            controller.MovementSuspended = true;
            controller.CollisionSuspended = true;
            var velocity = new Vector3(5f, -3f, 0f);
            controller.UpdateVelocity(ref velocity, 0.02f);

            Assert.That(velocity, Is.EqualTo(Vector3.zero).Using(Comparer));
            Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.False);

            controller.MovementSuspended = false;
            controller.CollisionSuspended = false;
            Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.True);
        }

        [Test]
        public void CatalogAsset_ListsSkyfall_WithTunedStartingValuesAndComponents()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Skyfall, out var entry), Is.True);
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Skyfall), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(entry.DisplayName, Is.EqualTo("Skyfall"));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);

            var prefab = entry.AbilityPrefab;
            var delivery = prefab.GetComponent<SkyfallDelivery>();
            Assert.That(delivery, Is.Not.Null);
            Assert.That(prefab.GetComponent<SkyfallKnockbackEffect>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<SkyfallFeedbackEffect>(), Is.Not.Null);
            var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/Players/DefaultVirtualCamera.prefab");
            Assert.That(cameraPrefab, Is.Not.Null);
            Assert.That(cameraPrefab.GetComponent<SkyfallCinemachineCamera>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<SphereAoEResolver>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<FacingAim>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<ManaCost>().Amount, Is.EqualTo(75f).Within(0.001f));
            Assert.That(prefab.GetComponent<CooldownCost>().Duration, Is.EqualTo(6f).Within(0.001f));
            Assert.That(prefab.GetComponent<DamageEffect>().Damage, Is.EqualTo(Damage).Within(0.001f));
            Assert.That(
                prefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.Skyfall));

            Assert.That(delivery.LeapDuration, Is.EqualTo(0.18f).Within(0.001f));
            Assert.That(delivery.LeapHeight, Is.EqualTo(10f).Within(0.001f));
            Assert.That(delivery.MarkLeadDistance, Is.EqualTo(2f).Within(0.001f));
            Assert.That(delivery.AimDuration, Is.EqualTo(1f).Within(0.001f));
            Assert.That(delivery.AimSlideSpeed, Is.EqualTo(12f).Within(0.001f));
            Assert.That(delivery.PlungeHeight, Is.EqualTo(12f).Within(0.001f));
            Assert.That(delivery.PlungeStartSpeed, Is.EqualTo(72f).Within(0.001f));
            Assert.That(delivery.PlungeAccel, Is.EqualTo(28f).Within(0.001f));
            Assert.That(delivery.ImpactRadius, Is.EqualTo(2.8f).Within(0.001f));
            Assert.That(delivery.LandHold, Is.EqualTo(0.22f).Within(0.001f));

            var knockback = prefab.GetComponent<SkyfallKnockbackEffect>();
            Assert.That(knockback.KnockDistance, Is.EqualTo(KnockDistance).Within(0.001f));
            Assert.That(knockback.KnockTime, Is.EqualTo(KnockTime).Within(0.001f));
            Assert.That(knockback.KnockHeight, Is.EqualTo(KnockHeight).Within(0.001f));
        }

        private static void Tick(Rig rig, float deltaTime, float moveInput = 0f)
        {
            rig.Ability.Context.MoveInput = moveInput;
            rig.Ability.Tick(deltaTime);
        }

        private static void StepMotor(Rig rig, float duration)
        {
            const float step = 0.05f;
            var remaining = duration;
            while (remaining > 0f)
            {
                var dt = remaining < step ? remaining : step;
                var velocity = Vector3.zero;
                rig.Movement.UpdateVelocity(ref velocity, dt);
                remaining -= dt;
            }
        }

        private static void DestroyNamed(string objectName)
        {
            GameObject found;
            while ((found = GameObject.Find(objectName)) != null)
            {
                Object.DestroyImmediate(found);
            }
        }

        private static void InvokeAwake(object target)
        {
            var method = target.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }

        private Rig CreateRig()
        {
            var lane = nextLane++;
            var origin = new Vector3(5000f + (lane * 80f), 0f, 0f);
            var owner = new GameObject($"SkyfallOwner{lane}");
            owner.SetActive(false);
            owner.transform.position = origin;
            this.spawned.Add(owner);

            var body = new GameObject("Body");
            body.transform.SetParent(owner.transform, false);
            var bodyRenderer = body.AddComponent<MeshRenderer>();

            var facing = owner.AddComponent<FacingStub>();
            facing.FacingSign = 1;
            var camera = owner.AddComponent<SkyfallCameraStub>();
            var movement = owner.AddComponent<CharacterMovementController>();
            var health = owner.AddComponent<HealthBehaviour>();
            var caster = owner.AddComponent<AbilityCasterModule>();

            var abilityGo = new GameObject("Skyfall");
            abilityGo.transform.SetParent(owner.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            cooldown.SetDuration(6f);
            var aim = abilityGo.AddComponent<FacingAim>();
            aim.HeightOffset = 1f;
            var resolver = abilityGo.AddComponent<SphereAoEResolver>();
            resolver.SkipSelf = true;
            var delivery = abilityGo.AddComponent<SkyfallDelivery>();
            var damage = abilityGo.AddComponent<DamageEffect>();
            damage.Damage = Damage;
            var knockback = abilityGo.AddComponent<SkyfallKnockbackEffect>();
            knockback.KnockDistance = KnockDistance;
            knockback.KnockTime = KnockTime;
            knockback.KnockHeight = KnockHeight;
            ability.AutoBindFromSiblings();

            this.CreateSolid(
                new Vector3(origin.x, -0.5f, 0f),
                new Vector3(200f, 1f, 20f),
                damageable: false);
            this.CreateSolid(
                new Vector3(origin.x - ArenaHalfWidth - 0.5f, 3f, 0f),
                new Vector3(1f, 6f, 4f),
                damageable: false);
            this.CreateSolid(
                new Vector3(origin.x + ArenaHalfWidth + 0.5f, 3f, 0f),
                new Vector3(1f, 6f, 4f),
                damageable: false);

            owner.SetActive(true);
            if (health.Health == null)
            {
                InvokeAwake(health);
            }

            ability.BindCaster(caster);
            damage.Damage = Damage;
            Physics.SyncTransforms();

            return new Rig
            {
                Owner = owner,
                Origin = origin,
                Ability = ability,
                Delivery = delivery,
                Health = health,
                Movement = movement,
                BodyRenderer = bodyRenderer,
                Camera = camera,
            };
        }

        private Enemy CreateEnemy(Vector3 position)
        {
            var go = new GameObject("SkyfallEnemy");
            this.spawned.Add(go);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.8f, 1.2f, 0.8f);
            var health = go.AddComponent<HealthBehaviour>();
            if (health.Health == null)
            {
                InvokeAwake(health);
            }

            return new Enemy
            {
                GameObject = go,
                Health = health,
            };
        }

        private void CreateSolid(Vector3 center, Vector3 size, bool damageable)
        {
            var go = new GameObject(damageable ? "SkyfallEnemy" : "SkyfallSolid");
            this.spawned.Add(go);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            if (damageable)
            {
                var health = go.AddComponent<HealthBehaviour>();
                if (health.Health == null)
                {
                    InvokeAwake(health);
                }
            }
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public Vector3 Origin;
            public Ability Ability;
            public SkyfallDelivery Delivery;
            public HealthBehaviour Health;
            public CharacterMovementController Movement;
            public Renderer BodyRenderer;
            public SkyfallCameraStub Camera;
        }

        private sealed class Enemy
        {
            public GameObject GameObject;
            public HealthBehaviour Health;
        }

        private sealed class FacingStub : MonoBehaviour, IAbilityFacing
        {
            public int FacingSign { get; set; } = 1;
        }

        private sealed class SkyfallCameraStub : MonoBehaviour, ISkyfallCamera
        {
            public Transform FollowTarget { get; private set; }

            public int FollowCount { get; private set; }

            public int RestoreCount { get; private set; }

            public int KickCount { get; private set; }

            public float LastKickForce { get; private set; }

            public void Follow(Transform target)
            {
                this.FollowTarget = target;
                this.FollowCount++;
            }

            public void Restore()
            {
                this.FollowTarget = null;
                this.RestoreCount++;
            }

            public void Kick(float force)
            {
                this.KickCount++;
                this.LastKickForce = force;
            }
        }
    }
}
