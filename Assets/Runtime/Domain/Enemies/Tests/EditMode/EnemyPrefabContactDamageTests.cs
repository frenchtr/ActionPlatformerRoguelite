using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.Tests.EditMode
{
    public class EnemyPrefabContactDamageTests
    {
        [TestCase("Assets/Runtime/Content/Enemies/MeleeEnemy.prefab")]
        [TestCase("Assets/Runtime/Content/Enemies/RangedEnemy.prefab")]
        [TestCase("Assets/Runtime/Content/Encounters/Elite/Elite.prefab")]
        [TestCase("Assets/Runtime/Content/Encounters/Boss/Boss.prefab")]
        public void Prefab_HasNoContactDamage(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);

            var components = prefab.GetComponentsInChildren<MonoBehaviour>(true);
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                Assert.That(component, Is.Not.Null, path + " has a missing script.");
                Assert.That(component.GetType().Name, Is.Not.EqualTo("ContactDamageBehaviour"), path);
            }
        }
    }
}
