using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Presentation
{
    public class PresentationEffectContextTests
    {
        [Test]
        public void Presentation_CanBuildEffectAndConditionContexts()
        {
            var originator = new GameObject(nameof(Presentation_CanBuildEffectAndConditionContexts));
            var bank = originator.AddComponent<ConditionBank>();
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            boon.name = "presentation-boon";
            var effectContext = new EffectContext(
                bank,
                boon,
                originator,
                1f,
                0.1f);
            var conditionContext = new ConditionContext(bank, 0.1f);

            Assert.AreSame(bank, effectContext.Subject);
            Assert.AreSame(boon, effectContext.Source);
            Assert.AreSame(originator, effectContext.Originator);
            Assert.AreEqual(0.1f, effectContext.DeltaTime, 0.001f);
            Assert.AreSame(bank, conditionContext.Subject);
            Assert.AreEqual(0.1f, conditionContext.DeltaTime, 0.001f);

            Object.DestroyImmediate(boon);
            Object.DestroyImmediate(originator);
        }

        [Test]
        public void Presentation_InvokesContentTemplateThroughNewContext()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            boon.name = "presentation-upgrade";
            var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modify, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", 12f);
            var context = ContentEffectContexts.ForBoon(host, boon);

            modify.Create(context).Invoke();

            Assert.That(health.Maximum.Value, Is.EqualTo(112f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(boon));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(boon);
            health.Dispose();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class HealthOwner : IHasHealth
        {
            public HealthOwner(IHealth health)
            {
                this.Health = health;
            }

            public IHealth Health { get; set; }
        }

        private sealed class Host : IRunHost
        {
            private readonly Dictionary<System.Type, object> map = new();

            public Host With<T>(T capability) where T : class
            {
                this.map[typeof(T)] = capability;
                return this;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.map.TryGetValue(typeof(T), out var value) && value is T typed)
                {
                    capability = typed;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
