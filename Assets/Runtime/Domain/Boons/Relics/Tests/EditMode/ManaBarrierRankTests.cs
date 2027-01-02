using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class ManaBarrierRankTests
    {
        [Test]
        public void Ranks_ReplaceTheAbsorptionRatio_OnTheSameCondition()
        {
            var player = new GameObject(nameof(ManaBarrierRankTests));
            player.SetActive(false);
            var signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var health = player.AddComponent<HealthBehaviour>();
            var mana = player.AddComponent<ManaBehaviour>();
            var bank = player.AddComponent<ConditionBank>();
            var stacks = player.AddComponent<TakenBoonBehaviour>();
            Set(health, "signalBus", signalBus);
            Set(mana, "signalBus", signalBus);
            Invoke(health, "Awake");
            Invoke(mana, "Awake");
            Invoke(health, "Start");
            Invoke(mana, "Start");
            player.SetActive(true);

            var template = ScriptableObject.CreateInstance<ConditionTemplate>();
            Set(template, "duration", 0f);
            Set(template, "maxStacks", 1);
            Set(template, "persistsUntilRemoved", true);
            var mitigate = ScriptableObject.CreateInstance<DamageMitigatorEffectTemplate>();
            var clear = ScriptableObject.CreateInstance<RemoveDamageMitigatorEffectTemplate>();
            Set(template, "onAppliedEntries", new[] { new EffectEntry(mitigate, 1f) });
            Set(template, "onRemovedEntries", new[] { new EffectEntry(clear, 0f) });
            var effect = ScriptableObject.CreateInstance<EnableManaBarrierEffectTemplate>();
            Set(effect, "conditionTemplate", template);
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            Set(relic, "id", "mana-barrier");
            Set(relic, "maxStacks", 4);
            Set(relic, "rankMode", BoonRankMode.Absolute);
            Set(relic, "rankValues", new[] { 0.1f, 0.25f, 0.5f, 1f });
            Set(relic, "effects", new EffectTemplate[] { effect });

            var host = new Host(new RelicInventory(), bank, stacks);
            relic.Apply(host);
            health.Health.TakeDamage(null, 30f, null);
            Assert.That(bank.Conditions.Count, Is.EqualTo(1));
            Assert.That(mana.Mana.Current.Value, Is.EqualTo(97f).Within(0.01f));
            Assert.That(health.Health.Current.Value, Is.EqualTo(73f).Within(0.01f));

            mana.Mana.Current.Base = 100f;
            health.Health.Current.Base = 100f;
            relic.Apply(host);
            relic.Apply(host);
            relic.Apply(host);
            Assert.That(bank.Conditions.Count, Is.EqualTo(1));
            Assert.That(stacks.Count(relic), Is.EqualTo(4));
            health.Health.TakeDamage(null, 30f, null);
            Assert.That(mana.Mana.Current.Value, Is.EqualTo(70f).Within(0.01f));
            Assert.That(health.Health.Current.Value, Is.EqualTo(100f).Within(0.01f));

            mana.Mana.Current.Base = 0f;
            health.Health.TakeDamage(null, 30f, null);
            Assert.That(health.Health.Current.Value, Is.EqualTo(70f).Within(0.01f));
            Assert.That(mana.Mana.Current.Value, Is.EqualTo(0f).Within(0.01f));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(mitigate);
            Object.DestroyImmediate(clear);
            Object.DestroyImmediate(effect);
            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(signalBus);
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class Host : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IConditionBank bank;
            private readonly TakenBoonBehaviour stacks;

            public Host(IRelicInventory inventory, IConditionBank bank, TakenBoonBehaviour stacks)
            {
                this.inventory = inventory;
                this.bank = bank;
                this.stacks = stacks;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inventoryCapability)
                {
                    capability = inventoryCapability;
                    return true;
                }

                if (this.bank is T bankCapability)
                {
                    capability = bankCapability;
                    return true;
                }

                if (this.stacks is T stackCapability)
                {
                    capability = stackCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
