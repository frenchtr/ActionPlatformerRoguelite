using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class GrappleDeliveryTests
    {
        private const float PullSpeed = 22f;
        private const float ArriveDistance = 1.15f;
        private const float StunDuration = 1f;
        private const float DamageMultiplier = 2f;
        private const float CooldownDuration = 4f;
        private const float ManaAmount = 50f;
        private const float ScreenEdgeMargin = 0.12f;
        private const string CatalogPath = "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset";
        private const string StunnedPath = "Assets/Runtime/Content/Conditions/Templates/Stunned.asset";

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
        public void Cast_HooksNearestEnemyInFacing_AndMissesWithoutOne()
        {
            var origin = NextOrigin();
            var player = this.CreatePlayer(origin, facingSign: 1);
            var behind = this.CreateEnemy(origin + new Vector3(-3f, 0f, 0f));
            var near = this.CreateEnemy(origin + new Vector3(2f, 0f, 0f));
            var far = this.CreateEnemy(origin + new Vector3(4f, 0f, 0f));

            Assert.That(player.Ability.TryCast(), Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(near.gameObject), Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(far.gameObject), Is.False);
            Assert.That(TargetSuppression.IsSuppressedOn(behind.gameObject), Is.False);
            Assert.That(player.Delivery.IsPulling, Is.True);

            var missOrigin = NextOrigin();
            var missPlayer = this.CreatePlayer(missOrigin, facingSign: 1);
            var wrongSide = this.CreateEnemy(missOrigin + new Vector3(-2f, 0f, 0f));
            var wrongStart = wrongSide.transform.position;

            Assert.That(missPlayer.Ability.TryCast(), Is.True);

            Assert.That(missPlayer.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(missPlayer.Cooldown.Remaining, Is.EqualTo(CooldownDuration).Within(0.001f));
            Assert.That(TargetSuppression.IsSuppressedOn(wrongSide.gameObject), Is.False);
            Assert.That(wrongSide.transform.position, Is.EqualTo(wrongStart));
        }

        [Test]
        public void Resolve_UsesCameraView_AndKeepsScreenEdgeMargin()
        {
            var origin = NextOrigin();
            var player = this.CreatePlayer(origin, facingSign: 1);
            var cameraGo = new GameObject("GrappleTestCamera");
            this.spawned.Add(cameraGo);
            cameraGo.transform.position = origin + new Vector3(0f, 0f, -10f);
            cameraGo.transform.rotation = Quaternion.identity;
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            camera.aspect = 1f;
            player.Resolver.ViewCamera = camera;

            var insideEdge = origin + new Vector3(0f, 0f, 0f);
            insideEdge = camera.ViewportToWorldPoint(new Vector3(1f + (ScreenEdgeMargin * 0.5f), 0.5f, 10f));
            insideEdge.z = origin.z;
            var inside = this.CreateEnemy(insideEdge);

            Assert.That(player.Ability.TryCast(), Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(inside.gameObject), Is.True, "enemy inside the screen-edge margin must be hooked");

            var outsideOrigin = NextOrigin();
            var outsidePlayer = this.CreatePlayer(outsideOrigin, facingSign: 1);
            var outsideCameraGo = new GameObject("GrappleTestCamera2");
            this.spawned.Add(outsideCameraGo);
            outsideCameraGo.transform.position = outsideOrigin + new Vector3(0f, 0f, -10f);
            outsideCameraGo.transform.rotation = Quaternion.identity;
            var outsideCamera = outsideCameraGo.AddComponent<Camera>();
            outsideCamera.orthographic = true;
            outsideCamera.orthographicSize = 10f;
            outsideCamera.aspect = 1f;
            outsidePlayer.Resolver.ViewCamera = outsideCamera;

            var outsidePoint = outsideCamera.ViewportToWorldPoint(new Vector3(1f + (ScreenEdgeMargin * 2f), 0.5f, 10f));
            outsidePoint.z = outsideOrigin.z;
            var outside = this.CreateEnemy(outsidePoint);
            var outsideStart = outside.transform.position;

            Assert.That(outsidePlayer.Ability.TryCast(), Is.True);
            Assert.That(outsidePlayer.Ability.State, Is.EqualTo(AbilityState.Idle), "enemy beyond the margin must not be hooked");
            Assert.That(TargetSuppression.IsSuppressedOn(outside.gameObject), Is.False);
            Assert.That(outside.transform.position, Is.EqualTo(outsideStart));
        }

        [Test]
        public void Pull_DragsEnemyInFrontOnXyPlane_AndSuppressesDuringThePull()
        {
            var origin = NextOrigin();
            var player = this.CreatePlayer(origin, facingSign: 1);
            var enemy = this.CreateEnemy(origin + new Vector3(3f, 0f, 1f));

            Assert.That(player.Ability.TryCast(), Is.True);
            Assert.That(player.Delivery.IsPulling, Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(enemy.gameObject), Is.True);

            player.Ability.Tick(0.05f);

            var expectedDestination = new Vector3(origin.x + ArriveDistance, origin.y, origin.z);
            Assert.That(Vector3.Distance(player.Delivery.Destination, expectedDestination), Is.LessThan(0.001f));
            Assert.That(enemy.transform.position.x, Is.EqualTo(origin.x + 3f - (PullSpeed * 0.05f)).Within(0.001f));
            Assert.That(enemy.transform.position.z, Is.EqualTo(origin.z).Within(0.001f), "pull stays on the XY play plane");
            Assert.That(player.Delivery.IsPulling, Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(enemy.gameObject), Is.True);
            Assert.That(player.Ability.State, Is.EqualTo(AbilityState.Firing));
        }

        [Test]
        public void Arrival_FacesEnemy_WeaponAttacksForDoubleDamageAndStun_ThenReleases()
        {
            var origin = NextOrigin();
            var player = this.CreatePlayer(origin, facingSign: 1);
            var enemy = this.CreateEnemy(origin + new Vector3(3f, 0f, 0f));

            Assert.That(player.Ability.TryCast(), Is.True);
            player.Movement.SetFacingSign(-1);

            player.Ability.Tick(0.2f);
            Physics.SyncTransforms();

            var destination = new Vector3(origin.x + ArriveDistance, origin.y, origin.z);
            Assert.That(Vector3.Distance(enemy.transform.position, destination), Is.LessThan(0.001f));
            Assert.That(player.Movement.FacingSign, Is.EqualTo(1), "arrival turns the player toward the enemy");
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f).Within(0.001f), "the hit resolves through the weapon swing");
            Assert.That(TargetSuppression.IsSuppressedOn(enemy.gameObject), Is.True);

            FinishWeaponCast(player.Weapon);
            Physics.SyncTransforms();

            var expected = 100f - (WeaponProfile.Shortsword.Damage * DamageMultiplier);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(expected).Within(0.001f));
            Assert.That(ConditionAilments.IsStunned(enemy.gameObject), Is.True);
            Assert.That(TargetSuppression.IsSuppressedOn(enemy.gameObject), Is.True, "suppression holds until the arrival hit resolves");

            player.Ability.Tick(0.1f);

            Assert.That(player.Ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(TargetSuppression.IsSuppressedOn(enemy.gameObject), Is.False);
            Assert.That(ConditionAilments.IsStunned(enemy.gameObject), Is.True);

            var bank = enemy.GetComponent<ConditionBank>();
            Assert.That(bank, Is.Not.Null);
            bank.Tick(StunDuration);
            Assert.That(ConditionAilments.IsStunned(enemy.gameObject), Is.False);

            this.TickWeapon(player.Weapon, new CharacterCommand { AttackDown = true }, 0.016f);
            FinishWeaponCast(player.Weapon);
            Physics.SyncTransforms();

            var normalDamage = WeaponProfile.Shortsword.Damage;
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(expected - normalDamage).Within(0.001f), "the grapple bonus is spent on one swing");
            Assert.That(ConditionAilments.IsStunned(enemy.gameObject), Is.False, "a normal swing does not stun");
        }

        [Test]
        public void SuppressedAndStunnedEnemy_CannotAct()
        {
            var enemy = new GameObject("GrappleAiEnemy");
            this.spawned.Add(enemy);
            var bridge = enemy.AddComponent<AICommandBridge>();
            bridge.SetMoveX(1f);
            Assert.That(bridge.Consume().MoveX, Is.EqualTo(1f).Within(0.001f));

            var suppression = TargetSuppression.Acquire(enemy);
            suppression.Suppress();
            Assert.That(EnemyActionGate.IsBlocked(enemy), Is.True);
            var blocked = bridge.Consume();
            Assert.That(blocked.MoveX, Is.EqualTo(0f).Within(0.001f));
            Assert.That(blocked.JumpDown, Is.False);
            Assert.That(blocked.JumpHeld, Is.False);

            suppression.Release();
            Assert.That(EnemyActionGate.IsBlocked(enemy), Is.False);
            bridge.SetMoveX(1f);
            Assert.That(bridge.Consume().MoveX, Is.EqualTo(1f).Within(0.001f));

            var stunned = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath);
            Assert.That(stunned, Is.Not.Null);
            var bank = enemy.AddComponent<ConditionBank>();
            bank.Apply(stunned, enemy, enemy);
            Assert.That(EnemyActionGate.IsBlocked(enemy), Is.True);
            bridge.SetMoveX(1f);
            Assert.That(bridge.Consume().MoveX, Is.EqualTo(0f).Within(0.001f));

            bank.Tick(StunDuration);
            Assert.That(EnemyActionGate.IsBlocked(enemy), Is.False);
            bridge.SetMoveX(1f);
            Assert.That(bridge.Consume().MoveX, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Catalog_ListsGrapple()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Grapple, out var entry), Is.True);
            Assert.That(entry.DisplayName, Is.EqualTo("Grapple"));
            Assert.That(entry.Description, Is.EqualTo("Hook the nearest on-screen foe in facing, pull them in, then weapon-attack."));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);

            var resolver = entry.AbilityPrefab.GetComponent<GrappleTargetResolver>();
            Assert.That(resolver, Is.Not.Null);
            Assert.That(resolver.ScreenEdgeMargin, Is.EqualTo(ScreenEdgeMargin).Within(0.001f));
            Assert.That(entry.AbilityPrefab.GetComponent<GrappleDelivery>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<FacingAim>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ManaCost>().Amount, Is.EqualTo(ManaAmount).Within(0.001f));
            Assert.That(entry.AbilityPrefab.GetComponent<CooldownCost>().Duration, Is.EqualTo(CooldownDuration).Within(0.001f));
            Assert.That(
                entry.AbilityPrefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.Grapple));

            var delivery = entry.AbilityPrefab.GetComponent<GrappleDelivery>();
            Assert.That(delivery.PullSpeed, Is.EqualTo(PullSpeed).Within(0.001f));
            Assert.That(delivery.ArriveDistance, Is.EqualTo(ArriveDistance).Within(0.001f));
            Assert.That(delivery.StunDuration, Is.EqualTo(StunDuration).Within(0.001f));
            Assert.That(delivery.DamageMultiplier, Is.EqualTo(DamageMultiplier).Within(0.001f));
            Assert.That(delivery.Stunned, Is.SameAs(AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath)));
        }

        private static Vector3 NextOrigin()
        {
            var lane = nextLane++;
            return new Vector3(5000f + (lane * 100f), 0f, 0f);
        }

        private PlayerRig CreatePlayer(Vector3 origin, int facingSign)
        {
            var root = new GameObject("GrappleOwner" + nextLane);
            root.SetActive(false);
            this.spawned.Add(root);
            root.transform.position = origin;

            var facing = root.AddComponent<FacingStub>();
            facing.FacingSign = facingSign;
            var movement = root.AddComponent<CharacterMovementController>();
            var caster = root.AddComponent<AbilityCasterModule>();

            var abilityGo = new GameObject("Grapple");
            abilityGo.transform.SetParent(root.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            cooldown.SetDuration(CooldownDuration);
            abilityGo.AddComponent<FacingAim>();
            var resolver = abilityGo.AddComponent<GrappleTargetResolver>();
            resolver.ScreenEdgeMargin = ScreenEdgeMargin;
            resolver.ViewCamera = CreateViewCamera(origin, this.spawned);
            var delivery = abilityGo.AddComponent<GrappleDelivery>();
            delivery.PullSpeed = PullSpeed;
            delivery.ArriveDistance = ArriveDistance;
            delivery.StunDuration = StunDuration;
            delivery.DamageMultiplier = DamageMultiplier;
            SetField(delivery, "stunned", AssetDatabase.LoadAssetAtPath<ConditionTemplate>(StunnedPath));

            var weaponGo = new GameObject("Weapon");
            weaponGo.transform.SetParent(root.transform, false);
            var weapon = weaponGo.AddComponent<WeaponModule>();
            var template = new GameObject("ShortswordTemplate");
            WeaponCast.ApplyProfile(template, WeaponProfile.Shortsword);
            weapon.Equip(template);
            Object.DestroyImmediate(template);

            root.SetActive(true);
            ability.BindCaster(caster);
            Physics.SyncTransforms();

            return new PlayerRig
            {
                Root = root,
                Ability = ability,
                Cooldown = cooldown,
                Resolver = resolver,
                Delivery = delivery,
                Movement = movement,
                Weapon = weapon,
            };
        }

        private static Camera CreateViewCamera(Vector3 origin, List<GameObject> spawned)
        {
            var cameraGo = new GameObject("GrappleLaneCamera");
            spawned.Add(cameraGo);
            cameraGo.transform.position = origin + new Vector3(0f, 0f, -10f);
            cameraGo.transform.rotation = Quaternion.identity;
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            camera.aspect = 1f;
            return camera;
        }

        private HealthBehaviour CreateEnemy(Vector3 position)
        {
            var go = new GameObject("GrappleEnemy");
            this.spawned.Add(go);
            go.transform.position = position;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            var health = go.AddComponent<HealthBehaviour>();
            InvokeMessage(health, "Awake");
            Physics.SyncTransforms();
            return health;
        }

        private void TickWeapon(WeaponModule weapon, CharacterCommand command, float deltaTime)
        {
            weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
            });
        }

        private static void FinishWeaponCast(WeaponModule weapon)
        {
            for (var i = 0; i < 8 && weapon.ActiveAbility != null && weapon.ActiveAbility.State != AbilityState.Idle; i++)
            {
                weapon.BeforeUpdate(new CharacterSimulationContext
                {
                    FacingSign = 1,
                    DeltaTime = 1f,
                });
            }
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class PlayerRig
        {
            public GameObject Root;
            public Ability Ability;
            public CooldownCost Cooldown;
            public GrappleTargetResolver Resolver;
            public GrappleDelivery Delivery;
            public CharacterMovementController Movement;
            public WeaponModule Weapon;
        }

        private sealed class FacingStub : MonoBehaviour, IAbilityFacing
        {
            public int FacingSign { get; set; } = 1;
        }
    }
}
