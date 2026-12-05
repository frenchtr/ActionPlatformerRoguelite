using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Relics
{
    public class HalveAttackCooldownAndDamageRelicTests
    {
        [Test]
        public void Apply_HalvesAttackDamageAndRecovery_AndOwnsRelic()
        {
            var go = new GameObject(nameof(Apply_HalvesAttackDamageAndRecovery_AndOwnsRelic));
            go.SetActive(false);
            var attack = go.AddComponent<AttackModule>();
            InvokeMessage(attack, "Awake");
            go.SetActive(true);

            var baselineDamage = attack.Damage.Value;
            var baselineRecovery = attack.RecoveryDuration;
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, attack);

            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            SetField(relic, "id", "tempo-edge");
            SetField(relic, "displayName", "Tempo Edge");
            SetField(
                relic,
                "description",
                "Primary attacks recover twice as fast for half damage. Trade power for hit volume.");
            SetField(relic, "effectType", RelicEffectType.HalveAttackCooldownAndDamage);

            Assert.That(attack.HasVolumeTrade, Is.False);

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(attack.HasVolumeTrade, Is.True);
            Assert.That(attack.Damage.Value, Is.EqualTo(baselineDamage * 0.5f));
            Assert.That(attack.RecoveryDuration, Is.EqualTo(baselineRecovery * 0.5f));

            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Apply_SecondTime_IsInventoryIdempotent()
        {
            var go = new GameObject(nameof(Apply_SecondTime_IsInventoryIdempotent));
            go.SetActive(false);
            var attack = go.AddComponent<AttackModule>();
            InvokeMessage(attack, "Awake");
            go.SetActive(true);

            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, attack);

            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            SetField(relic, "id", "tempo-edge");
            SetField(relic, "effectType", RelicEffectType.HalveAttackCooldownAndDamage);

            relic.Apply(host);
            var damageAfterFirst = attack.Damage.Value;
            var recoveryAfterFirst = attack.RecoveryDuration;

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(attack.Damage.Value, Is.EqualTo(damageAfterFirst));
            Assert.That(attack.RecoveryDuration, Is.EqualTo(recoveryAfterFirst));
            Assert.That(attack.HasVolumeTrade, Is.True);

            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnableVolumeTrade_ComposesWithFlatDamageBonus()
        {
            var go = new GameObject(nameof(EnableVolumeTrade_ComposesWithFlatDamageBonus));
            go.SetActive(false);
            var attack = go.AddComponent<AttackModule>();
            InvokeMessage(attack, "Awake");
            go.SetActive(true);

            var baseline = attack.Damage.Base;
            attack.AddDamageBonus(10f);
            attack.EnableVolumeTrade();

            Assert.That(attack.Damage.Base, Is.EqualTo(baseline + 10f));
            Assert.That(attack.Damage.Value, Is.EqualTo((baseline + 10f) * 0.5f));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Reset_ClearsVolumeTrade()
        {
            var go = new GameObject(nameof(Reset_ClearsVolumeTrade));
            go.SetActive(false);
            var attack = go.AddComponent<AttackModule>();
            InvokeMessage(attack, "Awake");
            go.SetActive(true);

            var baselineDamage = attack.Damage.Base;
            var baselineRecovery = attack.RecoveryDuration;

            attack.EnableVolumeTrade();
            attack.AddDamageBonus(8f);
            Assert.That(attack.HasVolumeTrade, Is.True);

            attack.Reset();

            Assert.That(attack.HasVolumeTrade, Is.False);
            Assert.That(attack.Damage.Base, Is.EqualTo(baselineDamage));
            Assert.That(attack.Damage.Value, Is.EqualTo(baselineDamage));
            Assert.That(attack.Damage.Modifiers.Count, Is.EqualTo(0));
            Assert.That(attack.RecoveryDuration, Is.EqualTo(baselineRecovery));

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

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private sealed class FakeHost : IOfferingHost
        {
            private readonly IRelicInventory inventory;
            private readonly IWeaponLoadout weapon;

            public FakeHost(IRelicInventory inventory, IWeaponLoadout weapon)
            {
                this.inventory = inventory;
                this.weapon = weapon;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.weapon is T loadout)
                {
                    capability = loadout;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
