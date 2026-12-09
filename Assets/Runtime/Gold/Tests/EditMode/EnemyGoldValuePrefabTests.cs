using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class EnemyGoldValuePrefabTests
    {
        [TestCase("Assets/Runtime/Enemy/PatrolSlashEnemy.prefab", 2)]
        [TestCase("Assets/Runtime/Elite/Elite.prefab", 8)]
        [TestCase("Assets/Runtime/Boss/Boss.prefab", 25)]
        public void CombatPrefab_DropsItsGold(string path, int amount)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);

            var value = prefab.GetComponent<EnemyGoldValue>();
            Assert.That(value, Is.Not.Null, path);
            Assert.That(value.Amount, Is.EqualTo(amount), path);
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
