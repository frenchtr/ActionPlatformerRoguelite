using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ConditionPayloadTests
    {
        [Test]
        public void Constructor_StoresSubjectAndDeltaTime()
        {
            var go = new GameObject(nameof(Constructor_StoresSubjectAndDeltaTime));
            var bank = go.AddComponent<ConditionBank>();

            var payload = new ConditionPayload(bank, 0.25f);

            Assert.AreSame(bank, payload.Subject);
            Assert.AreEqual(0.25f, payload.DeltaTime, 0.001f);

            Object.DestroyImmediate(go);
        }
    }
}
