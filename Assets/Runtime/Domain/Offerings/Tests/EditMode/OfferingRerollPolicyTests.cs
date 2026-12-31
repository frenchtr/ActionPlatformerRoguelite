using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingRerollPolicyTests
    {
        [Test]
        public void Resolve_AddsBaseAndAdditional_AndClampsNegatives()
        {
            var policy = ScriptableObject.CreateInstance<OfferingRerollPolicy>();
            SetField(policy, "baseRerollsPerOffering", 0);

            Assert.That(policy.Resolve(0), Is.EqualTo(0));
            Assert.That(policy.Resolve(1), Is.EqualTo(1));
            Assert.That(policy.Resolve(-3), Is.EqualTo(0));

            SetField(policy, "baseRerollsPerOffering", 2);
            Assert.That(policy.Resolve(1), Is.EqualTo(3));
            Assert.That(policy.Resolve(-1), Is.EqualTo(2));

            SetField(policy, "baseRerollsPerOffering", -4);
            Assert.That(policy.Resolve(3), Is.EqualTo(3));
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
