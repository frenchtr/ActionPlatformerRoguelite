using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ConditionOnKillRelayTests
    {
        [Test]
        public void DelayedApply_UsesStoredTemplateSourceOriginatorAndMagnitude()
        {
            var owner = new GameObject(nameof(DelayedApply_UsesStoredTemplateSourceOriginatorAndMagnitude));
            var originator = new GameObject("originator");
            IEffectSource source = new FakeEffectSource();
            var bank = owner.AddComponent<ConditionBank>();
            var relay = owner.AddComponent<ConditionOnKillRelay>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            bus.Initialize();
            SetField(relay, "signalBus", bus);
            relay.enabled = false;
            relay.enabled = true;

            var template = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(template, "duration", 3f);
            SetField(template, "maxStacks", 3);
            SetField(template, "stackRefreshMode", ConditionStackRefreshMode.RefreshAll);

            var register = ScriptableObject.CreateInstance<RegisterConditionOnKillEffectTemplate>();
            SetField(register, "conditionTemplate", template);
            register.Create(new EffectPayload(bank, source, originator, 4.5f)).Invoke();

            var killer = owner.AddComponent<FakeDamageSourceBehaviour>();
            ((ISignalBus)bus).Publish(new KilledSignal
            {
                Target = new FakeHasHealth(),
                Killer = killer,
            });

            Assert.That(bank.Count(template), Is.EqualTo(1));
            var delayed = bank.Conditions[0];
            Assert.That(delayed.Template, Is.SameAs(template));
            Assert.That(delayed.Source, Is.SameAs(source));
            Assert.That(delayed.Originator, Is.SameAs(originator));
            Assert.That(delayed.Magnitude, Is.EqualTo(4.5f).Within(0.001f));

            var directBankOwner = new GameObject("direct");
            var directBank = directBankOwner.AddComponent<ConditionBank>();
            var direct = directBank.Apply(template, source, originator, 4.5f);
            Assert.That(direct.Source, Is.SameAs(delayed.Source));
            Assert.That(direct.Originator, Is.SameAs(delayed.Originator));
            Assert.That(direct.Magnitude, Is.EqualTo(delayed.Magnitude).Within(0.001f));

            Object.DestroyImmediate(register);
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(bus);
            Object.DestroyImmediate(directBankOwner);
            Object.DestroyImmediate(originator);
            Object.DestroyImmediate(owner);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeEffectSource : IEffectSource
        {
        }

        private sealed class FakeDamageSourceBehaviour : MonoBehaviour, IDamageSource
        {
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }
    }
}
