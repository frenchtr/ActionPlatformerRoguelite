using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Tests.EditMode
{
    public sealed class OwnerInterfaceTests
    {
        [Test]
        public void VitalsCombatStatsEffectsAndEnemies_ExposeOwnerQueries()
        {
            var go = new GameObject("VitalsBody");
            go.SetActive(false);
            try
            {
                var health = go.AddComponent<HealthBehaviour>();
                go.SetActive(true);
                if (health.Health == null)
                {
                    typeof(HealthBehaviour)
                        .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(health, null);
                }

                IVitals vitals = new VitalsOwner(health);
                Assert.That(vitals.Health, Is.Not.Null);

                ICombat combat = CombatOwner.Shared;
                var before = vitals.Health.Current.Value;
                combat.ApplyDamage(health, null, 5f, null);
                Assert.That(vitals.Health.Current.Value, Is.EqualTo(before - 5f));

                var stats = new StatsOwner();
                stats.Set("power", vitals.Health.Current);
                Assert.That(stats.Get("power"), Is.SameAs(vitals.Health.Current));

                var applied = false;
                EffectsOwner.Shared.Apply(new FlagEffect(() => applied = true));
                Assert.That(applied, Is.True);

                Assert.That(EnemiesOwner.Shared.LivingCount, Is.GreaterThanOrEqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private sealed class FlagEffect : IEffect
        {
            private readonly System.Action apply;

            public FlagEffect(System.Action apply)
            {
                this.apply = apply;
            }

            public void Invoke()
            {
                this.apply();
            }
        }
    }
}
