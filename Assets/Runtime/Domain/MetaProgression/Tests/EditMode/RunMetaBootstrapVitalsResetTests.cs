using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class RunMetaBootstrapVitalsResetTests
    {
        [Test]
        public void ResetRunScopedVitals_RestoresHealthAndManaMaxima_AfterRunBumps()
        {
            var bus = new SignalBus();
            var healthOwner = new FakeHasHealth();
            var health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health(
                healthOwner,
                bus,
                100f);
            healthOwner.Health = health;

            var manaOwner = new FakeHasMana();
            var mana = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Mana.Mana(
                manaOwner,
                bus,
                50f);
            manaOwner.Mana = mana;

            health.Maximum.Base += 40f;
            health.TakeDamage(null, 30f, null);
            mana.Maximum.Base += 20f;
            mana.Spend(null, 15f);

            RunMetaBootstrap.ResetRunScopedVitals(health, 100f, mana, 50f);
            health.Reset();
            mana.Reset();

            Assert.AreEqual(100f, health.Maximum.Base, 0.001f);
            Assert.AreEqual(100f, health.Current.Value, 0.001f);
            Assert.AreEqual(50f, mana.Maximum.Base, 0.001f);
            Assert.AreEqual(50f, mana.Current.Value, 0.001f);

            health.Dispose();
            mana.Dispose();
        }

        [Test]
        public void GoldAndExperience_Reset_DoNotTouchMetaCurrency()
        {
            var gold = new GoldWallet();
            gold.Add(75);
            gold.Reset();
            Assert.AreEqual(0, gold.Balance);

            var bus = new SignalBus();
            var xpOwner = new FakeHasExperience();
            var experience = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Experience.Experience(
                xpOwner,
                bus,
                100f,
                startingLevel: 1);
            xpOwner.Experience = experience;
            experience.Gain(null, 250f);
            Assert.Greater(experience.Level, 1);

            experience.Reset();
            Assert.AreEqual(1, experience.Level);
            Assert.AreEqual(0f, experience.Current.Value, 0.001f);

            var meta = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            meta.Add(40);
            Assert.AreEqual(40, meta.Balance);

            Object.DestroyImmediate(meta);
            experience.Dispose();
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeHasMana : IHasMana
        {
            public IMana Mana { get; set; }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public IExperience Experience { get; set; }
        }
    }
}
