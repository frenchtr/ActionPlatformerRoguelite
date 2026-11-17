using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Tests.EditMode
{
    public class DebugConsolePlayerResolverTests
    {
        [Test]
        public void TryResolvePlayerHealth_FindsHealthBehaviourInScene()
        {
            var go = new GameObject("ResolverPlayer");
            try
            {
                var healthBehaviour = go.AddComponent<HealthBehaviour>();
                InvokePrivateAwake(healthBehaviour);

                var found = DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health);

                Assert.That(found, Is.True);
                Assert.That(health, Is.Not.Null);
                Assert.That(health.Maximum.Value, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TryResolveGoldWallet_FindsRunMetaBootstrapWallet()
        {
            var go = new GameObject("ResolverBootstrap");
            try
            {
                var bootstrap = go.AddComponent<RunMetaBootstrap>();
                InvokePrivateAwake(bootstrap);

                var found = DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet);

                Assert.That(found, Is.True);
                Assert.That(wallet, Is.Not.Null);
                Assert.That(wallet, Is.InstanceOf<IGoldWallet>());
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void InvokePrivateAwake(MonoBehaviour behaviour)
        {
            var awake = behaviour.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(awake, Is.Not.Null, $"{behaviour.GetType().Name} should declare Awake.");
            awake.Invoke(behaviour, null);
        }
    }
}
