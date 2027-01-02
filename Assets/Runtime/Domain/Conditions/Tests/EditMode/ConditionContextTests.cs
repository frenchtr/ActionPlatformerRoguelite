using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ConditionContextTests
    {
        [Test]
        public void Constructor_StoresSubjectAndDeltaTime()
        {
            var go = new GameObject(nameof(Constructor_StoresSubjectAndDeltaTime));
            var bank = go.AddComponent<ConditionBank>();

            var context = new ConditionContext(bank, 0.25f);

            Assert.AreSame(bank, context.Subject);
            Assert.AreEqual(0.25f, context.DeltaTime, 0.001f);

            Object.DestroyImmediate(go);
        }
    }
}
