using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Relics
{
    public class EnableDashContactDamageRelicTests
    {
        [Test]
        public void Apply_EnablesDashContactDamage_WithRelicAmount()
        {
            var go = new GameObject(nameof(Apply_EnablesDashContactDamage_WithRelicAmount));
            go.SetActive(false);
            go.AddComponent<DashModule>();
            var contact = go.AddComponent<DashContactDamageModule>();
            InvokeMessage(contact, "Awake");
            go.SetActive(true);

            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, contact);

            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            SetField(relic, "id", "phantom-edge");
            SetField(relic, "displayName", "Phantom Edge");
            SetField(
                relic,
                "description",
                "Dash through enemies to deal contact damage. Dash i-frames still protect you.");
            SetField(relic, "effectType", RelicEffectType.EnableDashContactDamage);
            SetField(relic, "amount", 10f);

            Assert.That(contact.IsEnabled, Is.False);

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(contact.IsEnabled, Is.True);
            Assert.That(contact.Damage, Is.EqualTo(10f));

            Object.DestroyImmediate(relic);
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
            private readonly IDashContactDamage dashContact;

            public FakeHost(IRelicInventory inventory, IDashContactDamage dashContact)
            {
                this.inventory = inventory;
                this.dashContact = dashContact;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.dashContact is T contact)
                {
                    capability = contact;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
