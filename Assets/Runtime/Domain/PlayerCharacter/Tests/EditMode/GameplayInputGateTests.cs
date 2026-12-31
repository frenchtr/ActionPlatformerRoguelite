using NUnit.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public sealed class GameplayInputGateTests
    {
        [Test]
        public void PushLock_LocksUntilMatchingPop()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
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
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("shop");
                gate.PushLock("shop");
                gate.PopLock("shop");
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void PopLock_Ui_DefersUnlockAcrossHoldFrames()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                gate.PopLock("ui");
                Assert.That(gate.IsLocked, Is.True, "UI unlock should hold for a few frames");

                for (var i = 0; i < global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate.DefaultUiReleaseHoldFrames - 1; i++)
                {
                    gate.Tick();
                    Assert.That(gate.IsLocked, Is.True, $"still locked after tick {i + 1}");
                }

                gate.Tick();
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void PushLock_DuringDeferredUiUnlock_CancelsDeferralAndRelocks()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                gate.PopLock("ui");
                Assert.That(gate.IsLocked, Is.True);

                gate.PushLock("ui");
                Assert.That(gate.IsLocked, Is.True);

                gate.PopLock("ui");
                for (var i = 0; i < global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate.DefaultUiReleaseHoldFrames; i++)
                {
                    gate.Tick();
                }

                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void Clear_CancelsDeferredUiUnlock()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                gate.PopLock("ui");
                Assert.That(gate.IsLocked, Is.True);

                gate.Clear();
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void ResetRuntimeState_AfterPushLock_Unlocks()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                Assert.That(gate.IsLocked, Is.True);

                gate.ResetRuntimeState();
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void ResetRuntimeState_DuringDeferredUiHold_ClearsHoldWithoutTicking()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                gate.PushLock("ui");
                gate.PopLock("ui");
                Assert.That(gate.IsLocked, Is.True);

                gate.ResetRuntimeState();
                Assert.That(gate.IsLocked, Is.False);

                gate.Tick();
                Assert.That(gate.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void ResetRuntimeState_DropsPriorListener_AndLaterPushDoesNotCallIt()
        {
            var gate = ScriptableObject.CreateInstance<global::TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.GameplayInputGate>();
            try
            {
                var priorCalls = 0;
                gate.PushLock("ui");
                gate.LockChanged += _ => priorCalls++;

                gate.ResetRuntimeState();
                Assert.That(priorCalls, Is.EqualTo(0));
                Assert.That(gate.IsLocked, Is.False);

                var laterCalls = 0;
                gate.LockChanged += _ => laterCalls++;
                gate.PushLock("ui");

                Assert.That(priorCalls, Is.EqualTo(0));
                Assert.That(laterCalls, Is.EqualTo(1));
                Assert.That(gate.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }
    }
}
