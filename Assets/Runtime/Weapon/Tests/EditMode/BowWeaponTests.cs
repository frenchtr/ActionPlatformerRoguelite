using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class BowWeaponTests
    {
        private GameObject player;
        private GameObject enemy;
        private GameObject wall;
        private WeaponModule weapon;
        private HealthBehaviour playerHealth;
        private HealthBehaviour enemyHealth;
        private StartingWeaponDefinition bow;
        private StartingWeaponDefinition sword;
        private CharacterAnimator animator;

        [SetUp]
        public void SetUp()
        {
            this.bow = CreateWeapon(
                "bow",
                StartingWeaponAttack.Bow,
                12f,
                0.75f,
                0.35f,
                new Vector3(0.4f, 0.4f, 0.6f),
                0f,
                0.35f,
                0.75f,
                0.35f,
                8f,
                24f,
                0.6f,
                null);
            this.sword = CreateWeapon(
                "shortsword",
                StartingWeaponAttack.Melee,
                14f,
                0.12f,
                0.23f,
                new Vector3(2f, 1.6f, 1.5f),
                1.3f,
                0f,
                0.75f,
                0.35f,
                8f,
                24f,
                0.6f,
                null);

            this.player = new GameObject("BowPlayer");
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            WeaponCast.Populate(this.player);
            var body = this.player.AddComponent<CapsuleCollider>();
            body.radius = 0.35f;
            body.height = 1.4f;
            body.center = new Vector3(0f, 0.7f, 0f);
            this.playerHealth = this.player.AddComponent<HealthBehaviour>();
            InvokeMessage(this.playerHealth, "Awake");
            this.animator = this.player.AddComponent<CharacterAnimator>();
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
            Assert.That(arrow.Damage, Is.EqualTo(12f * 0.35f).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Object.DestroyImmediate(arrow.gameObject);

            this.ReleaseTap();

            Assert.That(FindArrow(), Is.Null);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
        }

        [Test]
        public void FullDraw_DealsFullDamage_AndHoldingLongerDoesNotFire()
        {
            this.BeginDraw();
            this.Draw(0.75f);
            this.Draw(0.5f);

            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);

            this.Release();
            this.FlyUntilHit();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(88f).Within(0.001f));
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void FullDraw_FliesFartherThanATap()
        {
            this.ReleaseTap();
            var tap = FindArrow();
            tap.Tick(0.1f);
            var tapX = tap.transform.position.x;
            Object.DestroyImmediate(tap.gameObject);

            this.Step(0.35f);
            this.BeginDraw();
            this.Draw(0.75f);
            this.Release();
            var full = FindArrow();
            var origin = full.transform.position.x;
            full.Tick(0.1f);

            Assert.That(full.transform.position.x - origin, Is.GreaterThan(tapX + 1f));
            Object.DestroyImmediate(full.gameObject);
        }

        [Test]
        public void Arrow_StopsOnAWall_AndDoesNotHitTheEnemyBehindIt()
        {
            this.wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.wall.name = "Wall";
            this.wall.transform.position = new Vector3(2f, 1f, 0f);
            this.PlaceEnemy(6f);
            Physics.SyncTransforms();

            this.BeginDraw();
            this.Draw(0.75f);
            this.Release();
            var arrow = FindArrow();
            for (var i = 0; i < 8 && arrow != null; i++)
            {
                arrow.Tick(0.1f);
                arrow = FindArrow();
            }

            Assert.That(arrow, Is.Null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void SuppressAttack_DoesNotStartADraw()
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true, AttackHeld = true },
                FacingSign = 1,
                SuppressAttack = true,
                DeltaTime = 0.016f,
            });
            this.Release();

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void Cancel_DropsTheDraw_AndDoesNotLoose()
        {
            this.BeginDraw();
            Assert.That(this.weapon.IsDrawing, Is.True);

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackCancelled = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            this.Release();

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(FindArrow(), Is.Null);
        }

        [Test]
        public void DrawMarker_GrowsWithCharge()
        {
            this.BeginDraw();
            var feedback = this.player.GetComponentInChildren<BowDrawFeedback>();
            Assert.That(feedback.IsShowing, Is.True);
            var shortLength = feedback.ShownLength;

            this.Draw(0.75f);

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
        public void Equip_AppliesBowNumbers_AndShortswordRestoresTheSwing()
        {
            var charge = this.player.GetComponentInChildren<ChargeOnHoldTrigger>();
            var shot = charge.GetComponent<BowShot>();
            Assert.That(this.weapon.UsesBow, Is.True);
            Assert.That(this.weapon.Damage.Value, Is.EqualTo(12f).Within(0.001f));
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.MinSpeed, Is.EqualTo(8f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(24f).Within(0.001f));
            Assert.That(charge.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.35f).Within(0.001f));

            this.weapon.AddActiveDuration(0.1f);
            this.weapon.AddForwardReach(2f);
            this.weapon.AddHitboxSize(0.2f);
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(26f).Within(0.001f));
            Assert.That(shot.HitboxSize.x, Is.EqualTo(0.6f).Within(0.001f));

            this.weapon.Reset();
            Assert.That(charge.MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.MaxSpeed, Is.EqualTo(24f).Within(0.001f));

            this.weapon.Equip(this.sword);
            this.PlaceEnemy(1.5f);
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.UsesBow, Is.False);
            Assert.That(this.player.GetComponentInChildren<ChargeOnHoldTrigger>(true), Is.Null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void CatalogPrefab_EquipsAChargedBow()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Run/StartingWeapons/Starting Weapon Catalog.asset");
            var asset = catalog.Weapons[2];
            Assert.That(asset.BowPrefab, Is.Not.Null);

            this.weapon.Equip(this.sword);
            this.weapon.Equip(asset);

            Assert.That(this.weapon.UsesBow, Is.True);
            Assert.That(this.player.GetComponentInChildren<ChargeOnHoldTrigger>(true), Is.Not.Null);
            Assert.That(this.weapon.RangedAttackClip, Is.Not.Null);
            Assert.That(this.weapon.RangedAttackClip.name, Is.EqualTo("RangeAttack1"));
        }

        private void BeginDraw()
        {
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0f));
        }

        private void Draw(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackHeld = true }, deltaTime));
        }

        private void Release()
        {
            this.weapon.BeforeUpdate(this.Context(default, 0f));
        }

        private void ReleaseTap()
        {
            this.weapon.BeforeUpdate(this.Context(new CharacterCommand { AttackDown = true }, 0f));
        }

        private void Step(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Context(default, deltaTime));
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

        private static ArrowProjectile FindArrow()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return arrows.Length == 0 ? null : arrows[0];
        }

        private static StartingWeaponDefinition CreateWeapon(
            string id,
            StartingWeaponAttack attack,
            float damage,
            float activeDuration,
            float recoveryDuration,
            Vector3 hitboxSize,
            float forwardOffset,
            float impactShake,
            float maxDraw,
            float minFraction,
            float minSpeed,
            float maxSpeed,
            float lifetime,
            GameObject prefab)
        {
            var definition = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = id;
            serialized.FindProperty("damage").floatValue = damage;
            serialized.FindProperty("activeDuration").floatValue = activeDuration;
            serialized.FindProperty("recoveryDuration").floatValue = recoveryDuration;
            serialized.FindProperty("hitboxSize").vector3Value = hitboxSize;
            serialized.FindProperty("hitboxForwardOffset").floatValue = forwardOffset;
            serialized.FindProperty("impactShake").floatValue = impactShake;
            serialized.FindProperty("attack").enumValueIndex = (int)attack;
            serialized.FindProperty("maxDrawSeconds").floatValue = maxDraw;
            serialized.FindProperty("minDamageFraction").floatValue = minFraction;
            serialized.FindProperty("minArrowSpeed").floatValue = minSpeed;
            serialized.FindProperty("maxArrowSpeed").floatValue = maxSpeed;
            serialized.FindProperty("arrowLifetime").floatValue = lifetime;
            serialized.FindProperty("bowPrefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
