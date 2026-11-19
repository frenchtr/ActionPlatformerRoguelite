using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Application
{
    public class ApplicationServiceBindTests
    {
        private ApplicationService service;
        private GameObject playerGo;

        [SetUp]
        public void SetUp()
        {
            this.service = ScriptableObject.CreateInstance<ApplicationService>();
            this.playerGo = new GameObject("Player");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.service);
            Object.DestroyImmediate(this.playerGo);
        }

        [Test]
        public void BindGoldWallet_ExposesWallet_AndAllowsNull()
        {
            var wallet = new GoldWallet();

            this.service.BindGoldWallet(wallet);
            Assert.AreSame(wallet, this.service.GoldWallet);

            this.service.BindGoldWallet(null);
            Assert.IsNull(this.service.GoldWallet);
        }

        [Test]
        public void BindPlayer_ExposesPorts_AndAllowsNull()
        {
            var health = this.playerGo.AddComponent<HealthBehaviour>();
            var offeringHost = this.playerGo.AddComponent<OfferingHostBehaviour>();

            this.service.BindPlayer(this.playerGo.transform, health, offeringHost);

            Assert.AreSame(this.playerGo.transform, this.service.PlayerRoot);
            Assert.AreSame(health, this.service.PlayerHealth);
            Assert.AreSame(offeringHost, this.service.OfferingHost);

            this.service.BindPlayer(null, null, null);

            Assert.IsNull(this.service.PlayerRoot);
            Assert.IsNull(this.service.PlayerHealth);
            Assert.IsNull(this.service.OfferingHost);
        }

        [Test]
        public void BindRunLifecycle_ExposesLifecycle_AndAllowsNull()
        {
            var lifecycle = new StubRunLifecycle();

            this.service.BindRunLifecycle(lifecycle);
            Assert.AreSame(lifecycle, this.service.RunLifecycle);

            this.service.BindRunLifecycle(null);
            Assert.IsNull(this.service.RunLifecycle);
        }

        [Test]
        public void Dispose_ClearsBinds()
        {
            var wallet = new GoldWallet();
            var health = this.playerGo.AddComponent<HealthBehaviour>();
            var offeringHost = this.playerGo.AddComponent<OfferingHostBehaviour>();
            var lifecycle = new StubRunLifecycle();

            this.service.BindGoldWallet(wallet);
            this.service.BindPlayer(this.playerGo.transform, health, offeringHost);
            this.service.BindRunLifecycle(lifecycle);

            this.service.Dispose();

            Assert.IsNull(this.service.GoldWallet);
            Assert.IsNull(this.service.PlayerRoot);
            Assert.IsNull(this.service.PlayerHealth);
            Assert.IsNull(this.service.OfferingHost);
            Assert.IsNull(this.service.RunLifecycle);
        }

        private sealed class StubRunLifecycle : IRunLifecycle
        {
            public bool RunActive => false;

            public Task BeginRunAsync(StarterKitDefinition starterKit) => Task.CompletedTask;

            public Task RecoverFromDeathAsync() => Task.CompletedTask;
        }
    }
}
