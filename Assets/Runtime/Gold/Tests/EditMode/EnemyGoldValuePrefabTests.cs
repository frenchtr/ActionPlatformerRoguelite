using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class EnemyGoldValuePrefabTests
    {
        [TestCase("Assets/Runtime/Enemy/MeleeEnemy.prefab", 2)]
        [TestCase("Assets/Runtime/Enemy/RangedEnemy.prefab", 2)]
        [TestCase("Assets/Runtime/Elite/Elite.prefab", 8)]
        [TestCase("Assets/Runtime/Boss/Boss.prefab", 25)]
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
        public void TargetDummy_DropsNoGold()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/TargetDummy/TargetDummy.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<EnemyGoldValue>(), Is.Null);
        }
    }
}
