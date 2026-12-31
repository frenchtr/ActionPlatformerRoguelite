using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class ImpactShakeEffectTests
    {
        [Test]
        public void Apply_WithForce_PublishesOneShakePerTarget()
        {
            var go = new GameObject(nameof(Apply_WithForce_PublishesOneShakePerTarget));
            var effect = go.AddComponent<ImpactShakeEffect>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            effect.UseBus(bus);
            effect.Force = 0.85f;

            var count = 0;
            var force = 0f;
            ((ISignalBus)bus).Subscribe<WeaponImpactShakeSignal>(signal =>
            {
                count++;
                force = signal.Force;
            });

            var context = new AbilityContext();
            context.Targets.Add(new HitTarget());
            context.Targets.Add(new HitTarget());
            effect.Apply(context);

            Assert.That(count, Is.EqualTo(2));
            Assert.That(force, Is.EqualTo(0.85f).Within(0.001f));

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(bus);
        }

        [Test]
        public void Apply_WithZeroForce_PublishesNothing()
        {
            var go = new GameObject(nameof(Apply_WithZeroForce_PublishesNothing));
            var effect = go.AddComponent<ImpactShakeEffect>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            effect.UseBus(bus);

            var count = 0;
            ((ISignalBus)bus).Subscribe<WeaponImpactShakeSignal>(_ => count++);

            var context = new AbilityContext();
            context.Targets.Add(new HitTarget());
            effect.Apply(context);

            Assert.That(count, Is.EqualTo(0));

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(bus);
        }

        private sealed class HitTarget : IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
