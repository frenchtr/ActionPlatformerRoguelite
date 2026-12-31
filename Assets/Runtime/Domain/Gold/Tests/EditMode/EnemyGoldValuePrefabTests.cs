using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEditor;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class EnemyGoldValuePrefabTests
    {
        private const string PlayerPrefabPath =
            "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab";

        [Test]
        public void PlayerPrefab_HasALiveGoldWallet()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PlayerPrefabPath);

            var wallet = prefab.GetComponent<GoldWalletBehaviour>();
            Assert.That(wallet, Is.Not.Null, "Player prefab GoldWalletBehaviour is a missing script.");

            var player = prefab.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.PlayerCharacter>();
            Assert.That(player, Is.Not.Null, PlayerPrefabPath);
            Assert.That(player.GoldWallet, Is.SameAs(wallet));
        }

        [TestCase("Assets/Runtime/Content/Enemy/MeleeEnemy.prefab", 2)]
        [TestCase("Assets/Runtime/Content/Enemy/RangedEnemy.prefab", 2)]
        [TestCase("Assets/Runtime/Content/Elite/Elite.prefab", 8)]
        [TestCase("Assets/Runtime/Content/Boss/Boss.prefab", 25)]
        public void CombatPrefab_DropsItsGold(string path, int amount)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);

            var value = prefab.GetComponent<EnemyGoldValue>();
            Assert.That(value, Is.Not.Null, path);
            Assert.That(value.Amount, Is.EqualTo(amount), path);

            var serialized = new SerializedObject(value);
            Assert.That(serialized.FindProperty("signalBus").objectReferenceValue, Is.Not.Null, path);
            Assert.That(serialized.FindProperty("playerService").objectReferenceValue, Is.Not.Null, path);
        }

        [Test]
        public void Death_PaysItsAmountIntoThePlayerWallet()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            var player = new GameObject("player");
            player.SetActive(false);
            var wallet = player.AddComponent<GoldWalletBehaviour>();
            var face = player.AddComponent<WalletPlayer>();
            face.Wallet = wallet;
            player.SetActive(true);
            service.Bind(face);
            RunGoldAccess.Bind(wallet, wallet);

            var enemy = new GameObject("enemy");
            enemy.SetActive(false);
            var health = enemy.AddComponent<HealthBehaviour>();
            var gold = enemy.AddComponent<EnemyGoldValue>();
            SetReference(health, "signalBus", bus);
            SetInt(gold, "amount", 2);
            SetReference(gold, "signalBus", bus);
            SetReference(gold, "playerService", service);
            enemy.SetActive(true);
            if (health.Health == null)
            {
                InvokeMessage(health, "Awake");
                InvokeMessage(gold, "Awake");
                InvokeMessage(gold, "OnEnable");
            }

            try
            {
                health.Health.TakeDamage(null, health.Health.Maximum.Value, null);
                Assert.That(wallet.Balance, Is.EqualTo(2));

                ((TravisRFrench.Signals.ISignalBus)bus).Publish(new DiedSignal { Target = health });
                Assert.That(wallet.Balance, Is.EqualTo(2));
            }
            finally
            {
                RunGoldAccess.Unbind(wallet);
                service.Clear(face);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(bus);
                Object.DestroyImmediate(service);
            }
        }

        private static void SetReference(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class WalletPlayer : MonoBehaviour, IPlayer
        {
            public GoldWalletBehaviour Wallet;

            public Transform Root => this.transform;

            public HealthBehaviour Health => null;

            public RunHostBehaviour RunHost => null;

            public GoldWalletBehaviour GoldWallet => this.Wallet;
        }

        [Test]
        public void Death_PaysIntoThePlayerPrefabWallet()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PlayerPrefabPath);

            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            var player = Object.Instantiate(prefab);
            player.name = "PlayerPrefabGoldWallet";
            player.SetActive(false);
            var face = player.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.PlayerCharacter>();
            var wallet = player.GetComponent<GoldWalletBehaviour>();
            Assert.That(face, Is.Not.Null);
            Assert.That(wallet, Is.Not.Null);
            player.SetActive(true);
            InvokeMessage(face, "Awake");
            InvokeMessage(wallet, "OnEnable");
            service.Bind(face);

            var enemy = new GameObject("enemy");
            enemy.SetActive(false);
            var health = enemy.AddComponent<HealthBehaviour>();
            var gold = enemy.AddComponent<EnemyGoldValue>();
            SetReference(health, "signalBus", bus);
            SetInt(gold, "amount", 2);
            SetReference(gold, "signalBus", bus);
            SetReference(gold, "playerService", service);
            enemy.SetActive(true);
            if (health.Health == null)
            {
                InvokeMessage(health, "Awake");
                InvokeMessage(gold, "Awake");
                InvokeMessage(gold, "OnEnable");
            }

            try
            {
                var before = wallet.Balance;
                health.Health.TakeDamage(null, health.Health.Maximum.Value, null);
                Assert.That(wallet.Balance, Is.EqualTo(before + 2));
            }
            finally
            {
                RunGoldAccess.Unbind(wallet);
                service.Clear(face);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(bus);
                Object.DestroyImmediate(service);
            }
        }

        [Test]
        public void TargetDummy_DropsNoGold()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/TargetDummy/TargetDummy.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<EnemyGoldValue>(), Is.Null);
        }
    }
}
