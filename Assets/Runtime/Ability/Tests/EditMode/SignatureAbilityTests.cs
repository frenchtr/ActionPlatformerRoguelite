using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SignatureAbilityTests
    {
        private sealed class TestEntity : IHasAbilityCooldown
        {
            public IAbilityCooldown AbilityCooldown { get; set; }
        }

        [Test]
        public void Constructor_StartsReadyWithConfiguredDuration()
        {
            var entity = new TestEntity();
            var ability = new SignatureAbility(entity, null, 4f);
            entity.AbilityCooldown = ability;

            Assert.That(ability.IsReady, Is.True);
            Assert.That(ability.Remaining, Is.EqualTo(0f));
            Assert.That(ability.Duration, Is.EqualTo(4f));
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(1f));
        }

        [Test]
        public void TryCast_WhenReady_StartsCooldownAndPublishesSignals()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            AbilityCastSignal? cast = null;
            AbilityCooldownChangedSignal? changed = null;
            bus.Subscribe<AbilityCastSignal>(signal => cast = signal);
            bus.Subscribe<AbilityCooldownChangedSignal>(signal => changed = signal);

            var ability = new SignatureAbility(entity, bus, 5f);
            entity.AbilityCooldown = ability;

            var succeeded = ability.TryCast();

            Assert.That(succeeded, Is.True);
            Assert.That(ability.IsReady, Is.False);
            Assert.That(ability.Remaining, Is.EqualTo(5f));
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(0f));
            Assert.That(cast, Is.Not.Null);
            Assert.That(cast.Value.Target, Is.SameAs(entity));
            Assert.That(changed, Is.Not.Null);
            Assert.That(changed.Value.Target, Is.SameAs(entity));
            Assert.That(changed.Value.Remaining, Is.EqualTo(5f));
            Assert.That(changed.Value.Duration, Is.EqualTo(5f));
            Assert.That(changed.Value.IsReady, Is.False);
        }

        [Test]
        public void TryCast_WhileCooling_ReturnsFalseAndDoesNotPublish()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            var castCount = 0;
            var changedCount = 0;
            bus.Subscribe<AbilityCastSignal>(_ => castCount++);
            bus.Subscribe<AbilityCooldownChangedSignal>(_ => changedCount++);

            var ability = new SignatureAbility(entity, bus, 3f);
            entity.AbilityCooldown = ability;

            Assert.That(ability.TryCast(), Is.True);
            Assert.That(castCount, Is.EqualTo(1));
            Assert.That(changedCount, Is.EqualTo(1));

            Assert.That(ability.TryCast(), Is.False);
            Assert.That(castCount, Is.EqualTo(1));
            Assert.That(changedCount, Is.EqualTo(1));
            Assert.That(ability.IsReady, Is.False);
        }

        [Test]
        public void Tick_ReducesRemainingPublishesProgressAndBecomesReady()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            var changedCount = 0;
            AbilityCooldownChangedSignal? lastChanged = null;
            bus.Subscribe<AbilityCooldownChangedSignal>(signal =>
            {
                changedCount++;
                lastChanged = signal;
            });

            var ability = new SignatureAbility(entity, bus, 4f);
            entity.AbilityCooldown = ability;
            ability.TryCast();
            changedCount = 0;

            ability.Tick(1f);
            Assert.That(ability.IsReady, Is.False);
            Assert.That(ability.Remaining, Is.EqualTo(3f));
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(changedCount, Is.EqualTo(1));
            Assert.That(lastChanged, Is.Not.Null);
            Assert.That(lastChanged.Value.IsReady, Is.False);

            ability.Tick(3f);
            Assert.That(ability.IsReady, Is.True);
            Assert.That(ability.Remaining, Is.EqualTo(0f));
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(1f));
            Assert.That(changedCount, Is.EqualTo(2));
            Assert.That(lastChanged.Value.Target, Is.SameAs(entity));
            Assert.That(lastChanged.Value.IsReady, Is.True);
        }

        [Test]
        public void GetReadyPercentage_InterpolatesDuringCooldown()
        {
            var entity = new TestEntity();
            var ability = new SignatureAbility(entity, null, 10f);
            entity.AbilityCooldown = ability;

            ability.TryCast();
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(0f));

            ability.Tick(2.5f);
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(0.25f).Within(0.0001f));

            ability.Tick(5f);
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(0.75f).Within(0.0001f));
        }

        [Test]
        public void Reset_ClearsCooldownAndPublishesChanged()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            AbilityCooldownChangedSignal? changed = null;
            bus.Subscribe<AbilityCooldownChangedSignal>(signal => changed = signal);

            var ability = new SignatureAbility(entity, bus, 4f);
            entity.AbilityCooldown = ability;
            ability.TryCast();
            changed = null;

            ability.Reset();

            Assert.That(ability.IsReady, Is.True);
            Assert.That(ability.Remaining, Is.EqualTo(0f));
            Assert.That(ability.GetReadyPercentage(), Is.EqualTo(1f));
            Assert.That(changed, Is.Not.Null);
            Assert.That(changed.Value.IsReady, Is.True);
            Assert.That(changed.Value.Remaining, Is.EqualTo(0f));
        }
    }
}
