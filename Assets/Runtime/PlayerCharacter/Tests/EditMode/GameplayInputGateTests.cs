using NUnit.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public sealed class GameplayInputGateTests
    {
        [Test]
        public void PushLock_LocksUntilMatchingPop()
        {
            var gate = ScriptableObject.CreateInstance<Runtime.PlayerCharacter.GameplayInputGate>();
            try
            {
                Assert.That(gate.IsLocked, Is.False);

                gate.PushLock("shop");
                Assert.That(gate.IsLocked, Is.True);

                gate.PushLock("offering");
                Assert.That(gate.IsLocked, Is.True);

                gate.PopLock("shop");
                Assert.That(gate.IsLocked, Is.True);

                gate.PopLock("offering");
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void DuplicatePush_SameReason_DoesNotRequireDoublePop()
        {
            var gate = ScriptableObject.CreateInstance<Runtime.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                gate.PushLock("ui");
                gate.PopLock("ui");
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }
    }
}
