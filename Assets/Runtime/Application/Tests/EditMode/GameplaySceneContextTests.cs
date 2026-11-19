using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Application
{
    public class GameplaySceneContextTests
    {
        private GameObject contextGo;
        private GameObject metaGo;
        private GameObject playerGo;
        private GameObject runGo;

        [SetUp]
        public void SetUp()
        {
            this.contextGo = new GameObject("GameplaySceneContext");
            this.metaGo = new GameObject("RunMetaBootstrap");
            this.playerGo = new GameObject("Player");
            this.runGo = new GameObject("RunController");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.contextGo);
            Object.DestroyImmediate(this.metaGo);
            Object.DestroyImmediate(this.playerGo);
            Object.DestroyImmediate(this.runGo);
        }

        [Test]
        public void TryGet_WhenContextExists_ReturnsTrue()
        {
            var context = this.contextGo.AddComponent<GameplaySceneContext>();

            var found = GameplaySceneContext.TryGet(out var resolved);

            Assert.IsTrue(found);
            Assert.AreSame(context, resolved);
        }

        [Test]
        public void ResolveMissingReferences_FillsRunScopedPorts()
        {
            var health = this.playerGo.AddComponent<HealthBehaviour>();
            var bootstrap = this.metaGo.AddComponent<RunMetaBootstrap>();
            var runController = this.runGo.AddComponent<RunController>();
            var context = this.contextGo.AddComponent<GameplaySceneContext>();

            context.ResolveMissingReferences();

            Assert.AreSame(bootstrap, context.RunMetaBootstrap);
            Assert.AreSame(runController, context.RunController);
            Assert.AreSame(health, context.PlayerHealth);
        }

        [Test]
        public void GoldWallet_DelegatesToBootstrap()
        {
            this.playerGo.AddComponent<HealthBehaviour>();
            var bootstrap = this.metaGo.AddComponent<RunMetaBootstrap>();
            var context = this.contextGo.AddComponent<GameplaySceneContext>();
            context.ResolveMissingReferences();

            // Edit Mode does not invoke Awake; assert the port delegates to the bootstrap.
            Assert.AreSame(bootstrap, context.RunMetaBootstrap);
            Assert.AreEqual(bootstrap.GoldWallet, context.GoldWallet);
        }

        [Test]
        public void SignalBus_WhenNoApplication_IsNull()
        {
            var context = this.contextGo.AddComponent<GameplaySceneContext>();

            Assert.IsNull(context.SignalBus);
            Assert.IsNull(context.RunSession);
        }
    }
}
