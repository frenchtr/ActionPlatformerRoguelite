using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RollingThunderDeliveryTests
    {
        private const float Step = 2f;
        private const float Height = 1f;
        private const float Damage = 22f;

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
        public void SyncCast_StepsCentersForward_AndMirrorsWhenFacingLeft()
        {
            var right = this.CreateRig(1);
            right.Delivery.MaxSegments = 4;
            Assert.That(right.Ability.TryCast(), Is.True);

            Assert.That(right.Delivery.SpawnedCount, Is.EqualTo(4));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(
                    right.Delivery.SpawnedCenters[i],
                    Is.EqualTo(ExpectedCenter(right.Origin, 1, i)).Using(Comparer));
            }

            Assert.That(right.Snapshot.ActiveCounts, Has.All.LessThanOrEqualTo(4));
            Assert.That(right.Snapshot.JustSpawned, Has.All.True);

            var left = this.CreateRig(-1);
            left.Delivery.MaxSegments = 2;
            Assert.That(left.Ability.TryCast(), Is.True);
            Assert.That(left.Delivery.SpawnedCenters[0], Is.EqualTo(ExpectedCenter(left.Origin, -1, 0)).Using(Comparer));
            Assert.That(left.Delivery.SpawnedCenters[1], Is.EqualTo(ExpectedCenter(left.Origin, -1, 1)).Using(Comparer));
        }

        [Test]
        public void SyncCast_KeepsAtMostMaxActive_AndRetiresTheOldest()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxActive = 4;
            rig.Delivery.MaxSegments = 6;
            Assert.That(rig.Ability.TryCast(), Is.True);

            Assert.That(rig.Snapshot.ActiveCounts, Is.EqualTo(new[] { 1, 2, 3, 4, 4, 4 }));
            var fifth = rig.Snapshot.LiveCenters[4];
            Assert.That(fifth, Has.Length.EqualTo(4));
            var retired = rig.Delivery.SpawnedCenters[0];
            for (var i = 0; i < fifth.Length; i++)
            {
                Assert.That(Vector3.Distance(fifth[i], retired), Is.GreaterThan(0.5f));
            }

            Assert.That(fifth[0], Is.EqualTo(rig.Delivery.SpawnedCenters[1]).Using(Comparer));
        }

        [Test]
        public void MaxActive_ClampsToTheThreeThroughFiveBand()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxActive = 9;
            Assert.That(rig.Delivery.MaxActive, Is.EqualTo(5));
            rig.Delivery.MaxActive = 1;
            Assert.That(rig.Delivery.MaxActive, Is.EqualTo(3));
        }

        [Test]
        public void Wall_StopsTheNextSegment_AndAFloorDoesNot()
        {
            var wallRig = this.CreateRig(1);
            wallRig.Delivery.MaxSegments = 8;
            var blockedCenter = ExpectedCenter(wallRig.Origin, 1, 3);
            this.CreateSolid(blockedCenter, new Vector3(1f, 4f, 1f), damageable: false);
            Assert.That(wallRig.Ability.TryCast(), Is.True);
            Assert.That(wallRig.Delivery.SpawnedCount, Is.EqualTo(3));
            Assert.That(wallRig.Ability.State, Is.EqualTo(AbilityState.Idle));

            var floorRig = this.CreateRig(1);
            floorRig.Delivery.MaxSegments = 3;
            this.CreateSolid(
                floorRig.Origin + new Vector3(4f, -0.5f, 0f),
                new Vector3(20f, 1f, 4f),
                damageable: false);
            Assert.That(floorRig.Ability.TryCast(), Is.True);
            Assert.That(floorRig.Delivery.SpawnedCount, Is.EqualTo(3));
        }

        [Test]
        public void OwnerCollider_DoesNotStopTheLine()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxSegments = 3;
            var body = rig.Owner.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 1f, 0f);
            body.size = new Vector3(1f, 2f, 1f);
            Physics.SyncTransforms();

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.SpawnedCount, Is.EqualTo(3));
        }

        [Test]
        public void Enemy_DoesNotStopTheLine_AndEachSegmentDamagesItOnce()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxSegments = 4;
            var enemy = this.CreateSolid(
                ExpectedCenter(rig.Origin, 1, 1),
                new Vector3(0.8f, 1.2f, 0.8f),
                damageable: true);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.SpawnedCount, Is.EqualTo(4));
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
        }

        [Test]
        public void EnemyCoveringTwoSegments_TakesDamageFromEach()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxSegments = 4;
            var midpoint = (ExpectedCenter(rig.Origin, 1, 0) + ExpectedCenter(rig.Origin, 1, 1)) * 0.5f;
            var enemy = this.CreateSolid(midpoint, new Vector3(2.5f, 1.2f, 0.8f), damageable: true);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - (Damage * 2f)).Within(0.001f));
        }

        [Test]
        public void LiveSegment_DamagesAnEnemyWhoEntersAfterSpawn_OnlyOnce()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.SpawnInterval = 0.5f;
            rig.Delivery.MaxSegments = 4;
            var enemy = this.CreateSolid(
                rig.Origin + new Vector3(40f, Height, 0f),
                new Vector3(0.8f, 1.2f, 0.8f),
                damageable: true);

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Firing));

            enemy.transform.position = ExpectedCenter(rig.Origin, 1, 0);
            Physics.SyncTransforms();
            rig.Ability.Tick(0.05f);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
            Assert.That(rig.Snapshot.JustSpawned[rig.Snapshot.JustSpawned.Count - 1], Is.False);

            rig.Ability.Tick(0.05f);
            Assert.That(enemy.Health.Current.Value, Is.EqualTo(100f - Damage).Within(0.001f));
        }

        [Test]
        public void Cast_LocksOriginAndFacing()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.SpawnInterval = 0.5f;
            rig.Delivery.MaxSegments = 4;
            var origin = rig.Origin;

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Owner.transform.position = origin + new Vector3(30f, 0f, 0f);
            rig.Facing.FacingSign = -1;
            Physics.SyncTransforms();
            rig.Ability.Tick(0.5f);

            Assert.That(rig.Delivery.SpawnedCount, Is.EqualTo(2));
            Assert.That(rig.Delivery.SpawnedCenters[1], Is.EqualTo(ExpectedCenter(origin, 1, 1)).Using(Comparer));
        }

        [Test]
        public void ManaAndCooldown_CommitOnceForTheCast()
        {
            var rig = this.CreateRig(1, withMana: true);
            rig.Delivery.SpawnInterval = 0f;
            rig.Delivery.MaxSegments = 5;

            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.SpawnedCount, Is.EqualTo(5));
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(70f).Within(0.001f));
            Assert.That(rig.Ability.Cooldown.Remaining, Is.EqualTo(3.5f).Within(0.001f));
            Assert.That(rig.Ability.TryCast(), Is.False);
            Assert.That(rig.Mana.Current.Value, Is.EqualTo(70f).Within(0.001f));
        }

        [Test]
        public void UnobstructedCast_StopsAtTheSafetyCap()
        {
            var rig = this.CreateRig(1);
            rig.Delivery.MaxSegments = 3;
            Assert.That(rig.Ability.TryCast(), Is.True);
            Assert.That(rig.Delivery.SpawnedCount, Is.EqualTo(3));
            Assert.That(rig.Ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Feedback_DoesNotFlashWhenTheSegmentWasNotJustSpawned()
        {
            var go = new GameObject("RollingThunderFeedbackHost");
            this.spawned.Add(go);
            go.AddComponent<RollingThunderDelivery>();
            var feedback = go.AddComponent<RollingThunderFeedbackEffect>();

            feedback.Apply(new AbilityContext());

            Assert.That(GameObject.Find("RollingThunderFeedback"), Is.Null);
        }

        [Test]
        public void CatalogAsset_ListsRollingThunder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.RollingThunder, out var entry), Is.True);
            Assert.That(entry.DisplayName, Is.EqualTo("Rolling Thunder"));
            Assert.That(entry.Description, Is.EqualTo("Roll a line of strikes forward until it hits a wall."));
            Assert.That(entry.AbilityPrefab, Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<SegmentBoxResolver>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<RollingThunderDelivery>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<RollingThunderFeedbackEffect>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<FacingAim>(), Is.Not.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ForwardBoxResolver>(), Is.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<SelfAim>(), Is.Null);
            Assert.That(entry.AbilityPrefab.GetComponent<ManaCost>().Amount, Is.EqualTo(50f).Within(0.001f));
            Assert.That(entry.AbilityPrefab.GetComponent<CooldownCost>().Duration, Is.EqualTo(3.5f).Within(0.001f));
            Assert.That(entry.AbilityPrefab.GetComponent<DamageEffect>().Damage, Is.EqualTo(55f).Within(0.001f));
            var thunder = entry.AbilityPrefab.GetComponent<RollingThunderDelivery>();
            Assert.That(thunder.Step, Is.EqualTo(Step).Within(0.001f));
            Assert.That(thunder.SpawnInterval, Is.EqualTo(0.08f).Within(0.001f));
            Assert.That(thunder.SegmentSize.x - thunder.Step, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(thunder.SegmentLifetime, Is.EqualTo(0.32f).Within(0.001f));
            Assert.That(
                entry.AbilityPrefab.GetComponent<SignatureAbilityIdentity>().Id,
                Is.EqualTo(SignatureAbilityIds.RollingThunder));
        }

        private Rig CreateRig(int facingSign, bool withMana = false)
        {
            var lane = nextLane++;
            var origin = new Vector3(5000f + (lane * 80f), 0f, 0f);
            var owner = new GameObject($"RollingThunderOwner{lane}");
            owner.SetActive(false);
            owner.transform.position = origin;
            this.spawned.Add(owner);

            var facing = owner.AddComponent<FacingStub>();
            facing.FacingSign = facingSign;
            Mana mana = null;
            if (withMana)
            {
                mana = owner.AddComponent<ManaHost>().Init(new SignalBus(), 100f);
            }

            var caster = owner.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("RollingThunder");
            abilityGo.transform.SetParent(owner.transform, false);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            cooldown.SetDuration(3.5f);
            if (withMana)
            {
                var manaCost = abilityGo.AddComponent<ManaCost>();
                manaCost.Amount = 30f;
            }

            var aim = abilityGo.AddComponent<FacingAim>();
            aim.HeightOffset = Height;
            abilityGo.AddComponent<SegmentBoxResolver>();
            var delivery = abilityGo.AddComponent<RollingThunderDelivery>();
            var damage = abilityGo.AddComponent<DamageEffect>();
            damage.Damage = Damage;
            var snapshot = abilityGo.AddComponent<CastSnapshot>();

            delivery.SpawnInterval = 0f;
            delivery.Step = Step;
            delivery.SegmentSize = new Vector3(2.5f, 1.6f, 1.2f);
            delivery.MaxActive = 4;

            owner.SetActive(true);
            ability.BindCaster(caster);
            damage.Damage = Damage;
            Physics.SyncTransforms();

            return new Rig
            {
                Owner = owner,
                Origin = origin,
                Ability = ability,
                Delivery = delivery,
                Facing = facing,
                Mana = mana,
                Snapshot = snapshot,
            };
        }

        private TestHealthHost CreateSolid(Vector3 center, Vector3 size, bool damageable)
        {
            var go = new GameObject(damageable ? "RollingThunderEnemy" : "RollingThunderSolid");
            this.spawned.Add(go);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            TestHealthHost health = null;
            if (damageable)
            {
                health = go.AddComponent<TestHealthHost>();
                health.Init(new SignalBus(), 100f);
            }

            Physics.SyncTransforms();
            return health;
        }

        private static Vector3 ExpectedCenter(Vector3 ownerPosition, int facingSign, int index)
        {
            var sign = facingSign < 0 ? -1f : 1f;
            var aimOrigin = ownerPosition + (Vector3.up * Height);
            return aimOrigin + (Vector3.right * sign * ((index + 0.5f) * Step));
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public Vector3 Origin;
            public IAbilityCast Ability;
            public RollingThunderDelivery Delivery;
            public FacingStub Facing;
            public Mana Mana;
            public CastSnapshot Snapshot;
        }

        private sealed class TestHealthHost : MonoBehaviour, IHasHealth
        {
            public Health Health { get; private set; }

            IHealth IHasHealth.Health => this.Health;

            public Health Init(ISignalBus signalBus, float maximum)
            {
                this.Health = new Health(this, signalBus, maximum);
                this.Health.Reset();
                return this.Health;
            }

            private void OnDestroy()
            {
                this.Health?.Dispose();
            }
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

        private sealed class CastSnapshot : MonoBehaviour, IAbilityEffect
        {
            public readonly List<int> ActiveCounts = new();
            public readonly List<bool> JustSpawned = new();
            public readonly List<Vector3[]> LiveCenters = new();

            public void Apply(AbilityContext context)
            {
                var delivery = this.GetComponent<RollingThunderDelivery>();
                this.ActiveCounts.Add(delivery.ActiveCount);
                this.JustSpawned.Add(delivery.CurrentSegmentJustSpawned);
                var centers = new Vector3[delivery.ActiveCount];
                for (var i = 0; i < centers.Length; i++)
                {
                    centers[i] = delivery.GetLiveCenter(i);
                }

                this.LiveCenters.Add(centers);
            }
        }
    }
}
