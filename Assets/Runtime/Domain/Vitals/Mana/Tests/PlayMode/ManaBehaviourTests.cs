using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class ManaBehaviourTests
    {
        [UnityTest]
        public IEnumerator Awake_CreatesManaAtBaseMaximum()
        {
            var go = new GameObject(nameof(Awake_CreatesManaAtBaseMaximum));
            var behaviour = go.AddComponent<ManaBehaviour>();

            yield return null;

            Assert.That(behaviour.Mana, Is.Not.Null);
            Assert.That(behaviour.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(behaviour.Mana.Maximum.Value, Is.EqualTo(100f));

            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator SpendAndRestore_UpdateCurrentValue()
        {
            var go = new GameObject(nameof(SpendAndRestore_UpdateCurrentValue));
            var behaviour = go.AddComponent<ManaBehaviour>();

            yield return null;

            behaviour.Mana.Spend(null, 35f);
            Assert.That(behaviour.Mana.Current.Value, Is.EqualTo(65f));

            behaviour.Mana.Restore(null, 10f);
            Assert.That(behaviour.Mana.Current.Value, Is.EqualTo(75f));

            Object.Destroy(go);
        }
    }
}
