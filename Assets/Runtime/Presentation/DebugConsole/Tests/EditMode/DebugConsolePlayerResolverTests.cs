using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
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
        public void TryResolvePlayerHealth_UsesPlayerRootWhenChildIsTaggedAndEnemyHasHealth()
        {
            var root = new GameObject("ResolverPlayerRoot");
            var enemy = new GameObject("ResolverEnemy");
            try
            {
                root.tag = "Player";
                var playerHealthBehaviour = root.AddComponent<HealthBehaviour>();
                root.AddComponent<PlayerRoot>();
                InvokePrivateAwake(playerHealthBehaviour);

                var child = new GameObject("Capsule");
                child.tag = "Player";
                child.transform.SetParent(root.transform, false);

                var enemyHealthBehaviour = enemy.AddComponent<HealthBehaviour>();
                InvokePrivateAwake(enemyHealthBehaviour);

                var foundPlayer = DebugConsolePlayerResolver.TryResolvePlayer(out var player);
                var foundHealth = DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health);

                Assert.That(foundPlayer, Is.True);
                Assert.That(player, Is.SameAs(root));
                Assert.That(foundHealth, Is.True);
                Assert.That(health, Is.SameAs(playerHealthBehaviour.Health));
                Assert.That(health, Is.Not.SameAs(enemyHealthBehaviour.Health));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void TryResolveGoldWallet_FindsPlayerGoldWalletBehaviour()
        {
            var go = new GameObject("ResolverPlayerWallet");
            try
            {
                var behaviour = go.AddComponent<GoldWalletBehaviour>();
                InvokePrivateAwake(behaviour);

                var found = DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet);

                Assert.That(found, Is.True);
                Assert.That(wallet, Is.Not.Null);
                Assert.That(wallet, Is.SameAs(behaviour));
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
