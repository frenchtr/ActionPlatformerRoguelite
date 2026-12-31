using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityPipelineTests
    {
        [Test]
        public void PressTrigger_ActivatesInstantPulsePipeline_AndStartsCooldown()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 3f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(cooldown.IsReady, Is.False);
            Assert.That(cooldown.Remaining, Is.EqualTo(3f));
            Assert.That(ability.TryActivate(), Is.False);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_AffordableCast_SpendsMana()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(mana.Current.Value, Is.EqualTo(75f));
            Assert.That(ability.ManaCost, Is.SameAs(manaCost));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_InsufficientMana_BlocksActivationWhileCooldownReady()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 90f);
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            Assert.That(cooldown.IsReady, Is.True);
            Assert.That(ability.TryActivate(), Is.False);
            Assert.That(mana.Current.Value, Is.EqualTo(10f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_WhenManaFrozen_CastsEvenWhenManaTooLow_AndDoesNotSpend()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 90f);
            mana.IsFrozen = true;
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(mana.Current.Value, Is.EqualTo(10f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_WhenUnfrozenAfterFreeze_SpendsManaAgain()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.IsFrozen = true;
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(mana.Current.Value, Is.EqualTo(100f));

            mana.IsFrozen = false;
            cooldown.Configure(caster, bus, 0f);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(mana.Current.Value, Is.EqualTo(75f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ConvertManaCostToHealthCost_CastSpendsHealthNotMana()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var healthHost = root.AddComponent<PipelineHealthHost>();
            var health = healthHost.Init(bus, 100f);
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);
            ability.ConvertManaCostToHealthCost();

            Assert.That(ability.ManaCost, Is.Null);
            Assert.That(ability.HealthCost, Is.Not.Null);
            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(health.Current.Value, Is.EqualTo(75f));
            Assert.That(mana.Current.Value, Is.EqualTo(100f));
            Assert.That(cooldown.IsReady, Is.True);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_InsufficientMana_PublishesDenialWithoutSpending()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 90f);

            ManaDeniedSignal? denied = null;
            var spentDuringAttempt = 0;
            bus.Subscribe<ManaDeniedSignal>(signal => denied = signal);
            bus.Subscribe<SpentSignal>(_ => spentDuringAttempt++);

            var ability = CreateSignaturePulse(root, bus, manaCostAmount: 25f, cooldownDuration: 0f);

            Assert.That(ability.TryActivate(), Is.False);
            Assert.That(mana.Current.Value, Is.EqualTo(10f));
            Assert.That(spentDuringAttempt, Is.EqualTo(0));
            Assert.That(denied, Is.Not.Null);
            Assert.That(denied.Value.Target, Is.SameAs((IHasMana)manaHost));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void CanActivate_WhenManaIsShort_DoesNotPublishDenial()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 90f);

            var deniedCount = 0;
            bus.Subscribe<ManaDeniedSignal>(_ => deniedCount++);

            var ability = CreateSignaturePulse(root, bus, manaCostAmount: 25f, cooldownDuration: 0f);

            Assert.That(ability.CanActivate(), Is.False);
            Assert.That(deniedCount, Is.EqualTo(0));
            Assert.That(mana.Current.Value, Is.EqualTo(10f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ManaCost_AffordableCast_DoesNotPublishDenial()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);

            var deniedCount = 0;
            bus.Subscribe<ManaDeniedSignal>(_ => deniedCount++);

            var ability = CreateSignaturePulse(root, bus, manaCostAmount: 25f, cooldownDuration: 0f);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(deniedCount, Is.EqualTo(0));
            Assert.That(mana.Current.Value, Is.EqualTo(75f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void CooldownRejectsBeforeMana_DoesNotPublishDenial()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 90f);

            var deniedCount = 0;
            bus.Subscribe<ManaDeniedSignal>(_ => deniedCount++);

            var ability = CreateSignaturePulse(root, bus, manaCostAmount: 25f, cooldownDuration: 3f);
            Assert.That(ability.CooldownCost.TryBeginCooldown(), Is.True);
            Assert.That(ability.TryActivate(), Is.False);
            Assert.That(deniedCount, Is.EqualTo(0));
            Assert.That(mana.Current.Value, Is.EqualTo(10f));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void HealthCost_InsufficientHealth_PublishesHealthDenialOnly()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var healthHost = root.AddComponent<PipelineHealthHost>();
            var health = healthHost.Init(bus, 100f);
            health.Spend(null, 90f);
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);

            HealthDeniedSignal? healthDenied = null;
            var manaDeniedCount = 0;
            bus.Subscribe<HealthDeniedSignal>(signal => healthDenied = signal);
            bus.Subscribe<ManaDeniedSignal>(_ => manaDeniedCount++);

            var ability = CreateSignaturePulse(root, bus, manaCostAmount: 25f, cooldownDuration: 0f);
            ability.ConvertManaCostToHealthCost();

            Assert.That(ability.TryActivate(), Is.False);
            Assert.That(health.Current.Value, Is.EqualTo(10f));
            Assert.That(mana.Current.Value, Is.EqualTo(100f));
            Assert.That(manaDeniedCount, Is.EqualTo(0));
            Assert.That(healthDenied, Is.Not.Null);
            Assert.That(healthDenied.Value.Target, Is.SameAs((IHasHealth)healthHost));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ChannelTick_InsufficientMana_PublishesDenial()
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            mana.Spend(null, 100f);
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("Channel");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<ChannelDelivery>();
            cooldown.Configure(caster, bus, 0f);

            SetField(ability, "conditionComponents", new MonoBehaviour[] { cooldown });
            SetField(ability, "costComponents", new MonoBehaviour[] { cooldown });
            SetField(ability, "channelTickConditionComponents", new MonoBehaviour[] { manaCost });
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            var deniedCount = 0;
            bus.Subscribe<ManaDeniedSignal>(_ => deniedCount++);

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(deniedCount, Is.EqualTo(1));
            Assert.That(mana.Current.Value, Is.EqualTo(0f));
            Assert.That(ability.State, Is.EqualTo(AbilityState.Idle));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ChargeCost_SpendsAndRecharges()
        {
            var go = new GameObject("Charges");
            var cost = go.AddComponent<ChargeCost>();
            cost.Configure(2, 1f);

            Assert.That(cost.Evaluate(null), Is.True);
            cost.Commit(null);
            Assert.That(cost.Charges, Is.EqualTo(1));
            cost.Commit(null);
            Assert.That(cost.Charges, Is.EqualTo(0));
            Assert.That(cost.Evaluate(null), Is.False);

            cost.Tick(1f);
            Assert.That(cost.Charges, Is.EqualTo(1));
            Assert.That(cost.Evaluate(null), Is.True);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void TargetResolveUtility_SortsByHighestMissingHealth()
        {
            var bus = new SignalBus();
            var a = CreateHealth(bus, 100f, 40f);
            var b = CreateHealth(bus, 100f, 90f);
            var list = new List<IHasHealth> { b, a };

            TargetResolveUtility.Sort(list, default, TargetSortMode.HighestMissingHealth);

            Assert.That(list[0], Is.SameAs(a));
            Assert.That(list[1], Is.SameAs(b));
        }

        [Test]
        public void ChainDelivery_HopsUntilMaxOrNoTargets()
        {
            var root = new GameObject("ChainRoot");
            var ability = root.AddComponent<Ability>();
            var delivery = root.AddComponent<ChainDelivery>();
            delivery.MaxHops = 2;

            var bridge = root.AddComponent<QueuedResolverBridge>();
            var first = new GameObject("T1");
            var second = new GameObject("T2");
            var hostA = first.AddComponent<HealthHost>();
            var hostB = second.AddComponent<HealthHost>();
            bridge.Queue.Enqueue(hostA);
            bridge.Queue.Enqueue(hostB);

            ability.AutoBindFromSiblings();

            var context = new AbilityContext();
            context.ResetForCast(ability, null, root);
            context.AimData = new AimData { Origin = Vector3.zero, Radius = 5f };

            // Fire path resolves before delivery; seed the first hop.
            ability.ResolveTargets(context);
            Assert.That(context.Targets.Count, Is.EqualTo(1));

            var effectCalls = 0;
            delivery.Deliver(context, () => effectCalls++, () => { });

            Assert.That(effectCalls, Is.EqualTo(2));
            Assert.That(context.HopIndex, Is.EqualTo(1));
            Assert.That(context.ExcludedTargets.Contains(hostA), Is.True);

            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ChannelHoldTrigger_RaisesStoppedOnRelease()
        {
            var go = new GameObject("Channel");
            var trigger = go.AddComponent<ChannelHoldTrigger>();
            var triggered = 0;
            var stopped = 0;
            trigger.Triggered += () => triggered++;
            trigger.Stopped += () => stopped++;

            trigger.Pull();
            trigger.Release();

            Assert.That(triggered, Is.EqualTo(1));
            Assert.That(stopped, Is.EqualTo(1));

            Object.DestroyImmediate(go);
        }

        private static Ability CreateSignaturePulse(
            GameObject root,
            ISignalBus bus,
            float manaCostAmount,
            float cooldownDuration)
        {
            var caster = root.AddComponent<AbilityCasterModule>();
            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);

            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = manaCostAmount;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, cooldownDuration);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);
            return ability;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        private static IHasHealth CreateHealth(ISignalBus bus, float max, float current)
        {
            var host = new FakeHasHealth(bus, max);
            host.Health.TakeDamage(null, max - current, null);
            return host;
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus signalBus, float maximum)
            {
                this.Health = new Health(this, signalBus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class HealthHost : MonoBehaviour, IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class ManaHost : MonoBehaviour, IHasMana
        {
            public Mana Mana { get; private set; }

            IMana IHasMana.Mana => this.Mana;

            public Mana Init(ISignalBus signalBus, float maximum)
            {
                this.Mana = new Mana(this, signalBus, maximum);
                return this.Mana;
            }

            private void OnDestroy()
            {
                this.Mana?.Dispose();
            }
        }

        private sealed class PipelineHealthHost : MonoBehaviour, IHasHealth
        {
            public Health Health { get; private set; }

            IHealth IHasHealth.Health => this.Health;

            public Health Init(ISignalBus signalBus, float maximum)
            {
                this.Health = new Health(this, signalBus, maximum);
                return this.Health;
            }

            private void OnDestroy()
            {
                this.Health?.Dispose();
            }
        }

        private sealed class QueuedResolverBridge : MonoBehaviour, IAbilityTargetResolver
        {
            public readonly Queue<IHasHealth> Queue = new();

            public void Resolve(AbilityContext context)
            {
                context.Targets.Clear();
                if (this.Queue.Count > 0)
                {
                    context.Targets.Add(this.Queue.Dequeue());
                }
            }
        }
    }
}
