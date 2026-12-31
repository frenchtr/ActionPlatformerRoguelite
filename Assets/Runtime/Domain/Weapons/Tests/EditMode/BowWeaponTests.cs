using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapons
{
    public class BowWeaponTests
    {
        private GameObject player;
        private GameObject enemy;
        private GameObject wall;
        private GameObject secondEnemy;
        private WeaponModule weapon;
        private HealthBehaviour playerHealth;
        private HealthBehaviour enemyHealth;
        private GameObject bow;
        private GameObject sword;
        private CharacterAnimator animator;
        private RecordingAudio recorder;

        [SetUp]
        public void SetUp()
        {
            this.bow = CreateBowTemplate();
            this.sword = CreateSwordTemplate();

            this.player = new GameObject("BowPlayer");
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            var body = this.player.AddComponent<CapsuleCollider>();
            body.radius = 0.35f;
            body.height = 1.4f;
            body.center = new Vector3(0f, 0.7f, 0f);
            this.playerHealth = this.player.AddComponent<HealthBehaviour>();
            InvokeMessage(this.playerHealth, "Awake");
            this.animator = this.player.AddComponent<CharacterAnimator>();
            InvokeMessage(this.weapon, "Awake");
            this.player.SetActive(true);

            this.enemy = new GameObject("BowTarget");
            this.enemy.SetActive(false);
            var capsule = this.enemy.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            this.enemyHealth = this.enemy.AddComponent<HealthBehaviour>();
            InvokeMessage(this.enemyHealth, "Awake");
            this.enemy.SetActive(true);
            this.PlaceEnemy(3f);

            this.weapon.Equip(this.bow);
        }

        [TearDown]
        public void TearDown()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null)
                {
                    Object.DestroyImmediate(arrows[i].gameObject);
                }
            }

            if (this.wall != null)
            {
                Object.DestroyImmediate(this.wall);
            }

            if (this.secondEnemy != null)
            {
                Object.DestroyImmediate(this.secondEnemy);
            }

            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (this.enemy != null)
            {
                Object.DestroyImmediate(this.enemy);
            }

            if (this.bow != null)
            {
                Object.DestroyImmediate(this.bow);
            }

            if (this.sword != null)
            {
                Object.DestroyImmediate(this.sword);
            }
        }

        [Test]
        public void Tap_DealsTheMinimumFraction_AndDoesNotFireAgainDuringRecovery()
        {
            this.ReleaseTap();

            var arrow = FindArrow();
            Assert.That(arrow, Is.Not.Null);
            Assert.That(arrow.Damage, Is.EqualTo(30f * 0.35f).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Object.DestroyImmediate(arrow.gameObject);

            this.Step(0.1f);

            Assert.That(FindArrow(), Is.Null);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
        }

        [Test]
        public void AttackDuringRecovery_WaitsUntilTheNextArrowIsPulled()
        {
            this.PlaceEnemy(80f);
            this.ReleaseTap();
            Object.DestroyImmediate(FindArrow().gameObject);

            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.PressAttack();
            var recovery = this.player.GetComponentInChildren<TimedRecovery>().Duration;
            this.HoldAttack(recovery * 0.5f);
            Assert.That(FindArrow(), Is.Null);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.HoldAttack(recovery);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(FindArrow(), Is.Null);

            this.HoldAttack(this.weapon.MaxDrawSeconds * CharacterAnimationPose.BowPullShare);
            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));
            Assert.That(FindArrow(), Is.Null);
            this.Release();
            var second = FindArrow();
            Assert.That(second, Is.Not.Null);
            Assert.That(second.Damage, Is.EqualTo(30f * 0.35f).Within(0.001f));
            Object.DestroyImmediate(second.gameObject);
        }

        [Test]
        public void HoldBlock_ThroughRecovery_DoesNotDrawUntilAttackIsPressed()
        {
            this.ReleaseTap();
            Object.DestroyImmediate(FindArrow().gameObject);

            var recovery = this.player.GetComponentInChildren<TimedRecovery>().Duration;
            this.HoldBlock(recovery);
            this.HoldBlock(this.weapon.MaxDrawSeconds * CharacterAnimationPose.BowPullShare);
            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ArrowLoaded, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);

            this.PressAttack();
            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void UndrawnAttack_DoesNothing()
        {
            var pose = this.weapon.BowPoseVersion;
            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { AttackDown = true, AttackHeld = true },
                0.2f));
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackReleased = true }, 0f));

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.weapon.BowPoseVersion, Is.EqualTo(pose));
            Assert.That(FindArrow(), Is.Null);

            this.PressBlock();
            this.HoldBlock(0.2f);
            this.weapon.BeforeUpdate(this.Context(default, 0f));
            pose = this.weapon.BowPoseVersion;
            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { AttackDown = true, AttackHeld = true },
                0.2f));
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackReleased = true }, 0f));

            Assert.That(this.weapon.IsBowRaised, Is.False);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.weapon.BowPoseVersion, Is.EqualTo(pose));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void FireHold_ChargesTheShot_AndBlockAloneDoesNot()
        {
            this.PressBlock();
            this.HoldBlock(0.75f);

            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));
            Assert.That(this.weapon.ArrowLoaded, Is.True);
            Assert.That(FindArrow(), Is.Null);

            this.weapon.BeforeUpdate(this.Context(default, 0f));
            Assert.That(this.weapon.IsBowRaised, Is.False);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ArrowLoaded, Is.True);
            Assert.That(FindArrow(), Is.Null);

            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { AttackDown = true, AttackHeld = true },
                0f));
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackHeld = true }, 0.75f));
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));
            Assert.That(FindArrow(), Is.Null);

            this.PressBlock();
            Assert.That(this.weapon.BowPoseSkipsPull, Is.True);
            Assert.That(
                this.weapon.RaisePoseElapsed,
                Is.EqualTo(this.weapon.MaxDrawSeconds * CharacterAnimationPose.BowPullShare).Within(0.001f));

            this.PressAttack();
            Assert.That(FindArrow(), Is.Null);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));

            this.Release();
            var light = FindArrow();
            Assert.That(light, Is.Not.Null);
            Assert.That(light.Damage, Is.EqualTo(30f * 0.35f).Within(0.001f));
            Assert.That(light.Pierces, Is.False);
            Object.DestroyImmediate(light.gameObject);
            this.Step(1f);

            this.BeginDraw();
            this.HoldFire(0.75f);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(FindArrow(), Is.Null);

            this.Release();
            var heavy = FindArrow();
            Assert.That(heavy, Is.Not.Null);
            Assert.That(heavy.Damage, Is.EqualTo(30f).Within(0.001f));
            Assert.That(heavy.Pierces, Is.True);
        }

        [Test]
        public void Draw_UsesThePrefabManeuver_AndEvasionCancelsIt()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Weapons/Bow.prefab");
            var tuned = prefab.GetComponentInChildren<BowDrawManeuver>(true);
            Assert.That(tuned.MoveSpeedScale, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(tuned.JumpHeightScale, Is.EqualTo(0.25f).Within(0.001f));

            var move = this.player.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            move.StableMovementSharpness = 100f;
            var jump = this.player.AddComponent<JumpModule>();
            jump.JumpSpeed = 12f;
            var dash = this.player.AddComponent<DashModule>();
            var backstep = this.player.AddComponent<BackstepModule>();
            InvokeMessage(move, "Awake");
            InvokeMessage(jump, "Awake");
            InvokeMessage(dash, "Awake");
            InvokeMessage(backstep, "Awake");

            var walking = this.Simulate(
                new CharacterCommand { BlockDown = true, BlockHeld = true, MoveX = 1f, JumpDown = true, JumpHeld = true },
                0.05f);

            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(move.MoveSpeed.Value, Is.EqualTo(8f * 0.35f).Within(0.001f));
            Assert.That(jump.HeightScale, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(walking.x, Is.EqualTo(8f * 0.35f).Within(0.05f));
            Assert.That(walking.y, Is.EqualTo(12f * Mathf.Sqrt(0.25f)).Within(0.001f));

            this.Simulate(new CharacterCommand { BlockHeld = true, DashDown = true }, 0.016f);
            Assert.That(dash.IsDashing, Is.True);
            Assert.That(this.weapon.IsBowRaised, Is.False);
            Assert.That(move.MoveSpeed.Value, Is.EqualTo(8f).Within(0.001f));
            Assert.That(jump.HeightScale, Is.EqualTo(1f).Within(0.001f));

            this.Simulate(default, 1f);
            Assert.That(dash.IsDashing, Is.False);

            this.Simulate(new CharacterCommand { BlockDown = true, BlockHeld = true }, 0f);
            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(move.MoveSpeed.Value, Is.EqualTo(8f * 0.35f).Within(0.001f));

            this.Simulate(new CharacterCommand { BlockHeld = true, BackstepDown = true }, 0.016f);
            Assert.That(backstep.IsBackstepping, Is.True);
            Assert.That(this.weapon.IsBowRaised, Is.False);
            Assert.That(move.MoveSpeed.Value, Is.EqualTo(8f).Within(0.001f));
            Assert.That(jump.HeightScale, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void FullDraw_DealsFullDamage_AndHoldingLongerDoesNotFire()
        {
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.HoldFire(0.5f);

            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);

            this.Release();
            this.FlyUntilHit();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(70f).Within(0.001f));
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void WindupReduction_ShortensTheDraw_AndAFullHoldStillDealsFullDamage()
        {
            var charge = this.player.GetComponentInChildren<ChargeOnHoldTrigger>();
            this.weapon.ReduceWindupDuration(0.25f);
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.5f).Within(0.001f));

            this.BeginDraw();
            this.HoldFire(0.5f);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(1f).Within(0.001f));
            this.Release();
            this.FlyUntilHit();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(70f).Within(0.001f));

            this.weapon.ReduceWindupDuration(5f);
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(WeaponModule.MinimumWindupDuration).Within(0.001f));

            this.weapon.Reset();
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void FullDraw_FliesFartherThanATap()
        {
            this.PlaceEnemy(80f);
            this.ReleaseTap();
            var tap = FindArrow();
            tap.Tick(0.1f);
            var tapX = tap.transform.position.x;
            Object.DestroyImmediate(tap.gameObject);

            this.Step(0.35f);
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            var full = FindArrow();
            var origin = full.transform.position.x;
            full.Tick(0.1f);

            Assert.That(full.transform.position.x - origin, Is.GreaterThan(tapX + 1f));
            Object.DestroyImmediate(full.gameObject);
        }

        [Test]
        public void MidDraw_FliesBetweenATapAndAFullDraw()
        {
            this.PlaceEnemy(80f);

            this.ReleaseTap();
            var tap = FindArrow();
            var tapOrigin = tap.transform.position.x;
            tap.Tick(0.05f);
            var tapTravel = tap.transform.position.x - tapOrigin;
            Object.DestroyImmediate(tap.gameObject);

            this.Step(0.36f);
            this.BeginDraw();
            this.HoldFire(0.375f);
            this.Release();
            var mid = FindArrow();
            var midOrigin = mid.transform.position.x;
            mid.Tick(0.05f);
            var midTravel = mid.transform.position.x - midOrigin;
            Object.DestroyImmediate(mid.gameObject);

            this.Step(0.36f);
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            var full = FindArrow();
            var fullOrigin = full.transform.position.x;
            full.Tick(0.05f);
            var fullTravel = full.transform.position.x - fullOrigin;
            Object.DestroyImmediate(full.gameObject);

            Assert.That(tapTravel, Is.EqualTo(16f * 0.05f).Within(0.02f));
            Assert.That(midTravel, Is.GreaterThan(tapTravel));
            Assert.That(midTravel, Is.LessThan(fullTravel));
            Assert.That(fullTravel, Is.EqualTo(48f * 0.05f).Within(0.02f));
        }

        [Test]
        public void Arrow_HeadLeadsAndShaftFollowsAStraightFlight()
        {
            var sideways = CreateSidewaysArrowMesh();
            AssertShaftLeads(sideways, Vector3.right);
            AssertShaftLeads(sideways, Vector3.left);
            Object.DestroyImmediate(sideways);

            var archer = CatalogBow().GetComponentInChildren<BowShot>().ArrowVisual;
            Assert.That(archer, Is.Not.Null);
            AssertShaftLeads(archer, Vector3.right);
        }

        [Test]
        public void PartialDraw_FallsLessAsTheDrawGrows_AndAFullDrawStaysLevel()
        {
            // Keep this flight off leftover EditMode colliders from earlier fixtures.
            var lane = new Vector3(0f, 400f, 0f);
            this.player.transform.position = lane;
            this.enemy.transform.position = lane + new Vector3(40f, 0f, 0f);
            Physics.SyncTransforms();

            this.ReleaseTap();
            var tap = FindArrow();
            var tapOrigin = tap.transform.position;
            tap.Tick(0.2f);
            var tapDrop = tapOrigin.y - tap.transform.position.y;
            var tapTravel = tap.transform.position.x - tapOrigin.x;
            Assert.That(tapDrop, Is.GreaterThan(0.2f));
            Assert.That(tap.transform.forward.y, Is.LessThan(-0.05f));
            Object.DestroyImmediate(tap.gameObject);

            this.Step(0.36f);
            this.BeginDraw();
            this.HoldFire(0.375f);
            this.Release();
            var half = FindArrow();
            var halfOrigin = half.transform.position;
            half.Tick(0.2f);
            var halfDrop = halfOrigin.y - half.transform.position.y;
            Assert.That(halfDrop, Is.GreaterThan(0.05f));
            Assert.That(halfDrop, Is.LessThan(tapDrop));
            Assert.That(half.transform.position.x - halfOrigin.x, Is.GreaterThan(tapTravel));
            Object.DestroyImmediate(half.gameObject);

            this.Step(0.36f);
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            var full = FindArrow();
            var fullOrigin = full.transform.position;
            full.Tick(0.5f);
            Assert.That(FindArrow(), Is.Not.Null);
            Assert.That(full.transform.position.y, Is.EqualTo(fullOrigin.y).Within(0.001f));
            Assert.That(Mathf.Abs(full.transform.forward.y), Is.LessThan(0.001f));
            full.Tick(0.2f);
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void FallingArrow_HeadStaysAlongItsMotion()
        {
            var visual = CreateSidewaysArrowMesh();
            var arrow = ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                Speed = 8f,
                DropAcceleration = 12f,
                Lifetime = 2f,
                HitboxSize = new Vector3(0.4f, 0.4f, 0.6f),
                Visual = visual,
            });
            arrow.Tick(0.25f);
            var expected = new Vector3(8f, -3f, 0f).normalized;
            Assert.That(Vector3.Dot(arrow.transform.forward, expected), Is.GreaterThan(0.99f));
            var points = CollectWorldPoints(arrow.transform);
            Object.DestroyImmediate(arrow.gameObject);
            Object.DestroyImmediate(visual);
            var min = float.PositiveInfinity;
            var max = float.NegativeInfinity;
            for (var i = 0; i < points.Count; i++)
            {
                var along = Vector3.Dot(points[i], expected);
                min = Mathf.Min(min, along);
                max = Mathf.Max(max, along);
            }

            var length = max - min;
            Assert.That(EndSpread(points, max, expected, length), Is.LessThan(EndSpread(points, min, expected, length)));
        }

        [Test]
        public void Arrow_StopsOnAWall_AndDoesNotHitTheEnemyBehindIt()
        {
            this.wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.wall.name = "Wall";
            this.wall.transform.position = new Vector3(2f, 1f, 0f);
            this.PlaceEnemy(6f);
            Physics.SyncTransforms();

            var cues = this.BindAudio();
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            var arrow = FindArrow();
            for (var i = 0; i < 8 && arrow != null; i++)
            {
                arrow.Tick(0.1f);
                arrow = FindArrow();
            }

            Assert.That(arrow, Is.Null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(this.recorder.Played, Has.Member(cues.Surface));
            Assert.That(this.recorder.Played, Has.No.Member(cues.Impact));
        }

        [Test]
        public void DamageByDraw_ScalesTheShot_AndAnEmptyCurveUsesTheMinimumFraction()
        {
            var shot = this.player.GetComponentInChildren<BowShot>();
            shot.DamageByDraw = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.5f, 0.35f),
                new Keyframe(1f, 1f));

            this.BeginDraw();
            this.HoldFire(0.375f);
            this.Release();
            var mid = FindArrow();
            Assert.That(mid.Damage, Is.EqualTo(30f * 0.35f).Within(0.001f));
            Object.DestroyImmediate(mid.gameObject);

            this.Step(0.4f);
            shot.DamageByDraw = new AnimationCurve();
            this.ReleaseTap();
            Assert.That(FindArrow().Damage, Is.EqualTo(30f * 0.35f).Within(0.001f));
        }

        [Test]
        public void FullDraw_PiercesEveryEnemy_AndAPartialDrawStopsOnTheFirst()
        {
            var secondHealth = this.AddSecondEnemy(6f);
            this.BeginDraw();
            this.HoldFire(0.3f);
            this.Release();
            this.FlyArrow();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
            Assert.That(secondHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(FindArrow(), Is.Null);

            this.enemyHealth.Health.Current.Base = 10f;
            secondHealth.Health.Current.Base = 100f;
            this.Step(0.4f);
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            this.FlyArrow();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(0f).Within(0.001f));
            Assert.That(secondHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void SuppressAttack_DoesNotStartADraw()
        {
            this.PressBlock();
            this.HoldBlock(this.weapon.MaxDrawSeconds);
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true },
                FacingSign = 1,
                SuppressAttack = true,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.IsBowRaised, Is.True);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void Cancel_DropsTheDraw_AndDoesNotLoose()
        {
            this.BeginDraw();
            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.IsBowRaised, Is.True);

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackCancelled = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            this.weapon.BeforeUpdate(this.Context(default, 0f));

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void BlockRelease_DropsTheDraw_AndAttackReleaseLooses()
        {
            this.PressBlock();
            this.HoldBlock(0.2f);
            this.weapon.BeforeUpdate(this.Context(default, 0f));

            Assert.That(this.weapon.IsBowRaised, Is.False);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(FindArrow(), Is.Null);

            this.BeginDraw();
            this.HoldFire(0.2f);
            this.Release();

            Assert.That(FindArrow(), Is.Not.Null);
            Assert.That(this.weapon.IsDrawing, Is.False);
        }

        [Test]
        public void BlockRelease_WhileAttackIsHeld_LowersWithoutLoosing()
        {
            this.BeginDraw();
            this.HoldFire(0.4f);
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackHeld = true }, 0f));

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(0f).Within(0.001f));
            Assert.That(FindArrow(), Is.Null);
            Assert.That(this.weapon.ArrowLoaded, Is.True);
        }

        [Test]
        public void AttackHeldThroughRecovery_DoesNotDraw()
        {
            this.ReleaseTap();
            Object.DestroyImmediate(FindArrow().gameObject);

            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackHeld = true }, 0.5f));

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void ReleasingDuringThePull_LeavesTheBowUnloaded()
        {
            this.PressBlock();
            this.HoldBlock(0.05f);
            this.weapon.BeforeUpdate(this.Context(default, 0f));

            Assert.That(this.weapon.ArrowLoaded, Is.False);
            Assert.That(this.weapon.RaisePoseElapsed, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void DrawMarker_GrowsWithCharge()
        {
            this.BeginDraw();
            var feedback = this.player.GetComponentInChildren<BowDrawFeedback>();
            Assert.That(feedback.IsShowing, Is.True);
            var shortLength = feedback.ShownLength;

            this.HoldFire(0.75f);

            Assert.That(feedback.ShownLength, Is.GreaterThan(shortLength + 5f));
        }

        [Test]
        public void Draw_PosesTheSwing_AndATapDoesNot()
        {
            var idle = this.animator.Apply(0.016f);
            Assert.That(idle.IsSwinging, Is.False);

            this.BeginDraw();
            var drawing = this.animator.Apply(0.016f);

            Assert.That(drawing.IsSwinging, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Bow_DoesNotParryBlockOrRiposte_AndASwordRestoresDefense()
        {
            var parry = this.player.AddComponent<ParryModule>();
            var block = this.player.AddComponent<BlockModule>();
            InvokeMessage(parry, "Awake");
            InvokeMessage(block, "Awake");
            InvokeMessage(block, "OnEnable");
            this.weapon.Equip(this.bow);

            Assert.That(parry.ParryRange, Is.EqualTo(0f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(1f).Within(0.001f));

            var attack = this.enemy.AddComponent<OpenParryAttack>();
            attack.WorldPosition = this.player.transform.position + Vector3.right;
            var press = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            };
            Assert.That(parry.TryParryCandidates(press, new List<IParryableAttack> { attack }), Is.False);
            Assert.That(attack.DeflectCount, Is.EqualTo(0));

            block.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockHeld = true, BlockDown = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            });
            this.playerHealth.Health.TakeDamage(null, 20f, null);
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(80f).Within(0.001f));

            block.ChipDamageFraction = 0f;
            this.playerHealth.Health.TakeDamage(null, 10f, null);
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(80f).Within(0.001f));
            block.ChipDamageFraction = 1f;

            var window = new OpenWindow();
            Assert.That(block.TryArmTimedBlock(window), Is.False);
            block.FullBlockArmed = true;
            this.playerHealth.Health.TakeDamage(null, 20f, null);
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(60f).Within(0.001f));

            var riposte = this.enemy.AddComponent<RiposteVulnerabilityBehaviour>();
            riposte.ArmRiposteVulnerability(1f);
            this.BeginDraw();
            this.HoldFire(0.75f);
            this.Release();
            this.FlyUntilHit();
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(70f).Within(0.001f));
            Assert.That(riposte.IsRiposteVulnerable, Is.True);

            this.weapon.Equip(this.sword);
            Assert.That(parry.ParryRange, Is.EqualTo(WeaponProfile.Shortsword.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(WeaponProfile.Shortsword.ChipDamageFraction).Within(0.001f));
        }

        [Test]
        public void Equip_AppliesBowNumbers_AndShortswordRestoresTheSwing()
        {
            var charge = this.player.GetComponentInChildren<ChargeOnHoldTrigger>();
            var shot = charge.GetComponent<BowShot>();
            Assert.That(this.weapon.UsesBow, Is.True);
            Assert.That(this.weapon.Damage.Value, Is.EqualTo(30f).Within(0.001f));
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.MinSpeed, Is.EqualTo(16f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(48f).Within(0.001f));
            Assert.That(charge.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.35f).Within(0.001f));

            this.weapon.AddActiveDuration(0.1f);
            this.weapon.AddForwardReach(2f);
            this.weapon.AddHitboxSize(0.2f);
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(50f).Within(0.001f));
            Assert.That(shot.HitboxSize.x, Is.EqualTo(0.6f).Within(0.001f));

            this.weapon.Reset();
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(48f).Within(0.001f));

            this.weapon.Equip(this.sword);
            this.PlaceEnemy(1.5f);
            Physics.SyncTransforms();
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            for (var i = 0; i < 12 && this.enemyHealth.Health.Current.Value >= 100f; i++)
            {
                this.weapon.BeforeUpdate(new CharacterSimulationContext
                {
                    Command = default,
                    FacingSign = 1,
                    DeltaTime = 0.02f,
                });
            }

            Assert.That(this.weapon.UsesBow, Is.False);
            Assert.That(this.player.GetComponentInChildren<ChargeOnHoldTrigger>(true), Is.Null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void CatalogPrefab_EquipsAChargedBow()
        {
            var asset = CatalogBow();
            Assert.That(asset, Is.Not.Null);

            this.weapon.Equip(this.sword);
            this.weapon.Equip(asset);

            Assert.That(this.weapon.UsesBow, Is.True);
            Assert.That(this.player.GetComponentInChildren<ChargeOnHoldTrigger>(true), Is.Not.Null);
            Assert.That(this.weapon.BowRaiseClip.name, Is.EqualTo("A_POLY_BOW_Stand_Idle_BowDown_ToAiming_Neut"));
            Assert.That(this.weapon.BowDrawClip.name, Is.EqualTo("A_POLY_BOW_Stand_Aiming_ToDrawn_Neut"));
            Assert.That(this.weapon.BowLooseClip.name, Is.EqualTo("A_POLY_BOW_Stand_Shoot_ToAiming_Neut"));
            Assert.That(this.weapon.RangedMoveClip.name, Is.EqualTo("RangeAttack1_Run"));
            Assert.That(asset.GetComponentInChildren<BowShot>().ArrowVisual.name, Is.EqualTo("Archer-Arrow"));

            var audio = asset.GetComponentInChildren<BowFeedbackAudio>();
            Assert.That(audio.DrawCue.name, Is.EqualTo("Bow Draw"));
            Assert.That(audio.ReleaseCue.name, Is.EqualTo("Bow Release"));
            Assert.That(audio.ImpactCue.name, Is.EqualTo("Bow Impact"));
            Assert.That(audio.DrawCue.Resource, Is.Not.Null);
            Assert.That(audio.ReleaseCue.Resource, Is.Not.Null);
            Assert.That(audio.ImpactCue.Resource, Is.Not.Null);
            var grip = asset.GetComponent<HeldPropLoadout>().Pieces[0].Prefab;
            Assert.That(grip.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount, Is.GreaterThan(50));
        }

        [Test]
        public void Draw_PlaysOnce_AndReleasePlaysOnlyWhenTheArrowLooses()
        {
            var cues = this.BindAudio();
            this.BeginDraw();
            Assert.That(this.recorder.Played, Is.EqualTo(new[] { cues.Draw }));
            this.HoldFire(0.2f);
            Assert.That(this.recorder.Played.Count, Is.EqualTo(1));

            this.Release();

            Assert.That(this.recorder.Played, Is.EqualTo(new[] { cues.Draw, cues.Release }));
        }

        [Test]
        public void Cancel_DoesNotPlayTheRelease()
        {
            var cues = this.BindAudio();
            this.BeginDraw();
            this.recorder.Played.Clear();

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackCancelled = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.recorder.Played, Is.Empty);
            Assert.That(cues.Release, Is.Not.Null);
        }

        [Test]
        public void Arrow_PlaysImpactWhenItHits()
        {
            var cues = this.BindAudio();
            this.ReleaseTap();
            var arrow = FindArrow();
            for (var i = 0; i < 12 && arrow != null; i++)
            {
                arrow.Tick(0.1f);
                arrow = FindArrow();
            }

            Assert.That(this.recorder.Played, Has.Member(cues.Impact));
            Assert.That(this.recorder.Played, Has.No.Member(cues.Surface));
        }

        [Test]
        public void DrawShake_GrowsUntilFullDraw_AndStopsWhenTheDrawEnds()
        {
            var feedback = this.player.GetComponentInChildren<BowDrawFeedback>();
            this.BeginDraw();
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(0));

            this.HoldFire(0.09f);
            var early = feedback.LastShakeForce;
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(1));
            Assert.That(early, Is.EqualTo(0.1f * (0.09f / 0.75f)).Within(0.0001f));

            this.HoldFire(0.285f);
            var halfway = feedback.LastShakeForce;
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(2));
            Assert.That(halfway, Is.GreaterThan(early));
            Assert.That(halfway, Is.EqualTo(0.05f).Within(0.0001f));

            this.HoldFire(0.375f);
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(3));
            Assert.That(feedback.LastShakeForce, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(feedback.LastShakeForce, Is.GreaterThan(halfway));

            this.HoldFire(0.09f);
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(4));
            Assert.That(feedback.LastShakeForce, Is.EqualTo(0.1f).Within(0.0001f));

            this.Release();
            Assert.That(feedback.ReleaseShakes, Is.EqualTo(1));
            Assert.That(feedback.LastShakeForce, Is.EqualTo(0.1f).Within(0.0001f));
            this.Step(0.2f);
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(4));
            Assert.That(feedback.ReleaseShakes, Is.EqualTo(1));

            this.Step(0.36f);
            this.BeginDraw();
            this.HoldFire(0.09f);
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(5));
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackCancelled = true }, 0.2f));
            Assert.That(feedback.MaxHoldShakes, Is.EqualTo(5));
        }

        [Test]
        public void Equip_MountsTheBowOnTheLeftBowGrip_AndASwordLoadoutReplacesIt()
        {
            var weaponRotation = Quaternion.Euler(10f, 20f, 30f);
            var shieldRotation = Quaternion.Euler(0f, 90f, 0f);
            var weaponSlot = AddSlot("RightHandSlot", HandSide.Right, new Vector3(1f, 2f, 3f), weaponRotation);
            weaponSlot.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            var shieldSlot = AddSlot("LeftHandSlot", HandSide.Left, new Vector3(-4f, 5f, 6f), shieldRotation);
            var authored = new GameObject("AuthoredSword");
            authored.transform.SetParent(weaponSlot, false);
            var swordMesh = new GameObject("Sword");
            var shieldMesh = new GameObject("Shield");
            this.sword.AddComponent<HeldPropLoadout>().SetPieces(
                Wield(swordMesh, WieldHands.Right, GripClass.Sword, HandSide.Right),
                Wield(shieldMesh, WieldHands.Left, GripClass.Shield, HandSide.Left));

            this.weapon.Equip(CatalogBow());

            Assert.That(weaponSlot.localPosition, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(Quaternion.Dot(weaponSlot.localRotation, weaponRotation), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(weaponSlot.localScale, Is.EqualTo(new Vector3(1.5f, 1.5f, 1.5f)));
            Assert.That(shieldSlot.localPosition, Is.EqualTo(new Vector3(-4f, 5f, 6f)));
            Assert.That(Quaternion.Dot(shieldSlot.localRotation, shieldRotation), Is.EqualTo(1f).Within(0.0001f));
            AssertGripsEmpty(weaponSlot);
            var bowGrip = shieldSlot.GetComponent<HeldPropSlot>().FindGrip(GripClass.Bow).transform;
            Assert.That(bowGrip.childCount, Is.EqualTo(1));
            var bow = bowGrip.GetChild(0);
            Assert.That(bow.name, Is.EqualTo("RiggedBow"));
            Assert.That(bow.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(bow.localRotation, Quaternion.identity), Is.EqualTo(0f).Within(0.01f));
            Assert.That(bow.localScale, Is.EqualTo(Vector3.one));
            Assert.That(shieldSlot.GetComponent<HeldPropSlot>().FindGrip(GripClass.Shield).transform.childCount, Is.EqualTo(0));

            this.weapon.Equip(this.sword);
            Assert.That(weaponSlot.GetComponent<HeldPropSlot>().FindGrip(GripClass.Sword).transform.GetChild(0).name, Is.EqualTo("Sword"));
            Assert.That(shieldSlot.GetComponent<HeldPropSlot>().FindGrip(GripClass.Shield).transform.GetChild(0).name, Is.EqualTo("Shield"));
            Assert.That(bowGrip.childCount, Is.EqualTo(0));

            Object.DestroyImmediate(swordMesh);
            Object.DestroyImmediate(shieldMesh);
        }

        [Test]
        public void Bow_SelectsTheArcherWeaponType()
        {
            this.weapon.Equip(this.sword);
            this.weapon.Equip(CatalogBow());

            var rig = this.player.AddComponent<Animator>();
            rig.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                PlayerAnimatorBuilder.ControllerPath);
            var serialized = new SerializedObject(this.animator);
            serialized.FindProperty("animator").objectReferenceValue = rig;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            this.animator.Apply(0.016f);

            Assert.That(rig.runtimeAnimatorController, Is.SameAs(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerAnimatorBuilder.ControllerPath)));
            Assert.That(rig.GetInteger(CharacterAnimationParameters.WeaponType), Is.EqualTo(CharacterAnimationParameters.ArcherWeapon));
            var set = CatalogBow().GetComponent<WeaponAnimationSet>();
            Assert.That(set.WeaponType, Is.EqualTo(CharacterAnimationParameters.ArcherWeapon));
            Assert.That(set.Attack.name, Is.EqualTo("RangeAttack1"));
        }

        private (SoundCue Draw, SoundCue Release, SoundCue Impact, SoundCue Surface) BindAudio()
        {
            this.recorder = new RecordingAudio();
            var draw = ScriptableObject.CreateInstance<SoundCue>();
            var release = ScriptableObject.CreateInstance<SoundCue>();
            var impact = ScriptableObject.CreateInstance<SoundCue>();
            var surface = ScriptableObject.CreateInstance<SoundCue>();
            var audio = this.player.GetComponentInChildren<BowFeedbackAudio>();
            audio.UseAudio(this.recorder);
            audio.DrawCue = draw;
            audio.ReleaseCue = release;
            audio.ImpactCue = impact;
            audio.SurfaceCue = surface;
            return (draw, release, impact, surface);
        }

        private void PressBlock()
        {
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { BlockDown = true, BlockHeld = true }, 0f));
        }

        private void HoldBlock(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { BlockHeld = true }, deltaTime));
        }

        private void PressAttack()
        {
            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true },
                0f));
        }

        private void HoldAttack(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { BlockHeld = true, AttackHeld = true },
                deltaTime));
        }

        private void BeginDraw()
        {
            if (!this.weapon.IsBowRaised)
            {
                this.PressBlock();
            }

            if (!this.weapon.ArrowLoaded)
            {
                this.HoldBlock(this.weapon.MaxDrawSeconds * CharacterAnimationPose.BowPullShare);
            }

            this.PressAttack();
        }

        private void HoldFire(float deltaTime)
        {
            this.HoldAttack(deltaTime);
        }

        private void Release()
        {
            this.weapon.BeforeUpdate(this.Context(
                new CharacterCommand { BlockHeld = true, AttackReleased = true },
                0f));
        }

        private void ReleaseTap()
        {
            this.BeginDraw();
            this.Release();
        }

        private void Step(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Context(default, deltaTime));
        }

        private Vector3 Simulate(CharacterCommand command, float deltaTime)
        {
            var context = new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
                Motor = new CharacterMotorSnapshot
                {
                    IsStableOnGround = true,
                    FoundAnyGround = true,
                    CharacterUp = Vector3.up,
                    GroundNormal = Vector3.up,
                },
            };
            var velocity = Vector3.zero;
            CharacterMovementController.Simulate(
                context,
                this.player.GetComponents<CharacterModule>(),
                Vector3.zero,
                ref velocity);
            return velocity;
        }

        private CharacterSimulationContext Context(CharacterCommand command, float deltaTime)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
            };
        }

        private void FlyArrow()
        {
            var arrow = FindArrow();
            for (var i = 0; i < 12 && arrow != null; i++)
            {
                arrow.Tick(0.1f);
                arrow = FindArrow();
            }
        }

        private HealthBehaviour AddSecondEnemy(float x)
        {
            this.secondEnemy = new GameObject("PierceTarget");
            this.secondEnemy.SetActive(false);
            var capsule = this.secondEnemy.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            var health = this.secondEnemy.AddComponent<HealthBehaviour>();
            InvokeMessage(health, "Awake");
            this.secondEnemy.SetActive(true);
            this.secondEnemy.transform.position = new Vector3(x, 0f, 0f);
            Physics.SyncTransforms();
            return health;
        }

        private void FlyUntilHit()
        {
            var arrow = FindArrow();
            Assert.That(arrow, Is.Not.Null);
            for (var i = 0; i < 12 && arrow != null && this.enemyHealth.Health.Current.Value >= 100f; i++)
            {
                arrow.Tick(0.1f);
                arrow = FindArrow();
            }
        }

        private void PlaceEnemy(float x)
        {
            this.enemy.transform.position = new Vector3(x, 0f, 0f);
            Physics.SyncTransforms();
        }

        private Transform AddSlot(string name, HandSide hand, Vector3 position, Quaternion rotation)
        {
            var slot = new GameObject(name).transform;
            slot.SetParent(this.player.transform, false);
            slot.localPosition = position;
            slot.localRotation = rotation;
            slot.gameObject.AddComponent<HeldPropSlot>().SetHand(hand);
            var classes = new[] { GripClass.Sword, GripClass.Shield, GripClass.Greatsword, GripClass.Bow };
            for (var i = 0; i < classes.Length; i++)
            {
                var grip = new GameObject(classes[i].ToString());
                grip.transform.SetParent(slot, false);
                grip.AddComponent<HandGrip>().SetGrip(classes[i]);
            }

            return slot;
        }

        private static HeldPropLoadout.Piece Wield(
            GameObject mesh,
            WieldHands hands,
            GripClass grip,
            HandSide mountHand)
        {
            var wieldable = mesh.GetComponent<Wieldable>() ?? mesh.AddComponent<Wieldable>();
            wieldable.Configure(hands, grip, mountHand);
            return new HeldPropLoadout.Piece(mesh);
        }

        private static void AssertGripsEmpty(Transform hand)
        {
            var classes = new[] { GripClass.Sword, GripClass.Shield, GripClass.Greatsword, GripClass.Bow };
            for (var i = 0; i < classes.Length; i++)
            {
                Assert.That(hand.GetComponent<HeldPropSlot>().FindGrip(classes[i]).transform.childCount, Is.EqualTo(0));
            }
        }

        private static GameObject CatalogBow()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Content/Runs/StartingWeapons/Starting Weapon Catalog.asset");
            for (var i = 0; i < catalog.Weapons.Count; i++)
            {
                if (catalog.Weapons[i].Id == "bow")
                {
                    return catalog.Weapons[i].Prefab;
                }
            }

            return null;
        }

        private static void AssertShaftLeads(GameObject visual, Vector3 flight)
        {
            var arrow = ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = Vector3.zero,
                Direction = flight,
                Speed = 8f,
                Lifetime = 1f,
                HitboxSize = new Vector3(0.4f, 0.4f, 0.6f),
                Visual = visual,
            });

            var points = CollectWorldPoints(arrow.transform);
            Object.DestroyImmediate(arrow.gameObject);
            Assert.That(points.Count, Is.GreaterThan(2));

            var direction = flight.normalized;
            var min = float.PositiveInfinity;
            var max = float.NegativeInfinity;
            var minPoint = Vector3.zero;
            var maxPoint = Vector3.zero;
            for (var i = 0; i < points.Count; i++)
            {
                var along = Vector3.Dot(points[i], direction);
                if (along < min)
                {
                    min = along;
                    minPoint = points[i];
                }

                if (along > max)
                {
                    max = along;
                    maxPoint = points[i];
                }
            }

            var length = max - min;
            Assert.That(length, Is.GreaterThan(0.2f));
            var perpendicular = 0f;
            for (var i = 0; i < points.Count; i++)
            {
                perpendicular = Mathf.Max(perpendicular, Vector3.Cross(points[i], direction).magnitude);
            }

            Assert.That(length, Is.GreaterThan(perpendicular * 2f));
            var lead = EndSpread(points, max, direction, length);
            var trail = EndSpread(points, min, direction, length);
            Assert.That(lead, Is.LessThan(trail), $"head spread {lead} should be under fletching spread {trail}");
        }

        private static float EndSpread(List<Vector3> points, float end, Vector3 direction, float length)
        {
            var limit = length * 0.25f;
            var sum = 0f;
            var count = 0;
            for (var i = 0; i < points.Count; i++)
            {
                var along = Vector3.Dot(points[i], direction);
                if (Mathf.Abs(along - end) > limit)
                {
                    continue;
                }

                sum += Vector3.Cross(points[i], direction).magnitude;
                count++;
            }

            return count == 0 ? 0f : sum / count;
        }

        private static List<Vector3> CollectWorldPoints(Transform root)
        {
            var points = new List<Vector3>();
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (var i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                var vertices = mesh.vertices;
                var space = filters[i].transform;
                for (var v = 0; v < vertices.Length; v++)
                {
                    points.Add(space.TransformPoint(vertices[v]));
                }
            }

            var skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var i = 0; i < skinned.Length; i++)
            {
                if (skinned[i].sharedMesh == null)
                {
                    continue;
                }

                var baked = new Mesh();
                skinned[i].BakeMesh(baked);
                var vertices = baked.vertices;
                var space = skinned[i].transform;
                for (var v = 0; v < vertices.Length; v++)
                {
                    points.Add(space.TransformPoint(vertices[v]));
                }

                Object.DestroyImmediate(baked);
            }

            return points;
        }

        private static GameObject CreateSidewaysArrowMesh()
        {
            var mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(0f, 0f, 1.2f),
                    new Vector3(0.02f, 0f, 1.05f),
                    new Vector3(0f, 0.02f, 1.05f),
                    new Vector3(0f, 0f, -1.2f),
                    new Vector3(0.5f, 0.5f, -1f),
                    new Vector3(-0.5f, 0.5f, -1f),
                    new Vector3(0.5f, -0.5f, -1f),
                    new Vector3(-0.5f, -0.5f, -1f),
                },
            };

            var child = new GameObject("Shaft");
            child.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var root = new GameObject("SidewaysArrow");
            child.transform.SetParent(root.transform, false);
            return root;
        }

        private static ArrowProjectile FindArrow()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return arrows.Length == 0 ? null : arrows[0];
        }

        private static GameObject CreateBowTemplate()
        {
            var template = new GameObject("Bow");
            WeaponCast.ApplyBow(template);
            return template;
        }

        private static GameObject CreateSwordTemplate()
        {
            var template = new GameObject("Shortsword");
            var profile = WeaponProfile.Shortsword;
            profile.WindupDuration = 0f;
            profile.ActiveDuration = 0.12f;
            profile.HitboxSize = new Vector3(2f, 1.6f, 1.5f);
            profile.ForwardOffset = 1.3f;
            WeaponCast.ApplyProfile(template, profile);
            return template;
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class OpenWindow : IPreImpactDefenseWindowSource
        {
            public bool IsInPreImpactDefenseWindow => true;

            public float RemainingPreImpactDefenseWindow => 0.15f;
        }

        private sealed class OpenParryAttack : MonoBehaviour, IParryableAttack
        {
            public int DeflectCount { get; private set; }

            public bool IsInPreImpactDefenseWindow => true;

            public float RemainingPreImpactDefenseWindow => 0.15f;

            public bool IsParryWindowOpen => true;

            public Vector3 WorldPosition { get; set; }

            public CombatMoveId MoveId => CombatMoveId.MeleeSlash;

            public bool TryDeflect(Component parrier)
            {
                this.DeflectCount++;
                return true;
            }
        }

        private sealed class RecordingAudio : IAudioService
        {
            public readonly List<SoundCue> Played = new();

            public void Play(SoundCue cue)
            {
                this.Played.Add(cue);
            }

            public void Play(SoundCue cue, float volume)
            {
                this.Played.Add(cue);
            }

            public void PlayAt(SoundCue cue, Vector3 worldPosition)
            {
                this.Played.Add(cue);
            }

            public void Stop(SoundCue cue)
            {
            }

            public void Crossfade(SoundCue cue, float durationSeconds)
            {
            }

            public void TransitionTo(AudioSnapshotId snapshot)
            {
            }

            public void SetBusVolume(AudioBus bus, float linear01)
            {
            }
        }
    }
}
