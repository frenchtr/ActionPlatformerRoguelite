using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class ApplyConditionOnKillRelicTests
    {
        [Test]
        public void Apply_RegistersOnKillCondition_AndKillAddsStack()
        {
            var go = new GameObject(nameof(Apply_RegistersOnKillCondition_AndKillAddsStack));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            if (move.MoveSpeed is Stat stat)
            {
                stat.Base = 8f;
            }

            var bank = go.AddComponent<ConditionBank>();
            var relay = go.AddComponent<ConditionOnKillRelay>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            bus.Initialize();
            SetField(relay, "signalBus", bus);

            // Re-enable to subscribe after signal bus is assigned.
            relay.enabled = false;
            relay.enabled = true;

            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, bank, relay);

            var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modify, "statTarget", EffectStatTarget.MoveSpeed);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", 2f);

            var remove = ScriptableObject.CreateInstance<RemoveStatModifiersEffectTemplate>();
            SetField(remove, "statTarget", EffectStatTarget.MoveSpeed);

            var condition = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(condition, "id", "kill-momentum");
            SetField(condition, "duration", 3f);
            SetField(condition, "maxStacks", 5);
            SetField(condition, "stackRefreshMode", ConditionStackRefreshMode.RefreshAll);
            SetField(condition, "onAppliedEffects", new EffectTemplate[] { modify });
            SetField(condition, "onRemovedEffects", new EffectTemplate[] { remove });

            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            SetField(relic, "id", "bloodrush");
            SetField(relic, "displayName", "Bloodrush");
            SetField(
                relic,
                "description",
                "Kills grant short-lived move speed. Keep killing to keep the momentum.");
            var register = ScriptableObject.CreateInstance<RegisterConditionOnKillEffectTemplate>();
            SetField(register, "conditionTemplate", condition);
            SetField(relic, "effects", new EffectTemplate[] { register });

            relic.Apply(host);
            Assert.IsTrue(inventory.Owns(relic));

            var killer = go.AddComponent<FakeDamageSourceBehaviour>();
            ((ISignalBus)bus).Publish(new KilledSignal
            {
                Target = new FakeHasHealth(),
                Killer = killer,
            });

            Assert.AreEqual(1, bank.CountByTemplateId("kill-momentum"));
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);

            var other = new GameObject("other-killer");
            var foreignKiller = other.AddComponent<FakeDamageSourceBehaviour>();
            ((ISignalBus)bus).Publish(new KilledSignal
            {
                Target = new FakeHasHealth(),
                Killer = foreignKiller,
            });

            Assert.AreEqual(1, bank.CountByTemplateId("kill-momentum"));

            Object.DestroyImmediate(register);
            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(condition);
            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(remove);
            Object.DestroyImmediate(bus);
            Object.DestroyImmediate(other);
            Object.DestroyImmediate(go);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeDamageSourceBehaviour : MonoBehaviour, IDamageSource
        {
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IConditionBank bank;
            private readonly IConditionOnKillRelay relay;

            public FakeHost(
                IRelicInventory inventory,
                IConditionBank bank,
                IConditionOnKillRelay relay)
            {
                this.inventory = inventory;
                this.bank = bank;
                this.relay = relay;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.bank is T b)
                {
                    capability = b;
                    return true;
                }

                if (this.relay is T r)
                {
                    capability = r;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
