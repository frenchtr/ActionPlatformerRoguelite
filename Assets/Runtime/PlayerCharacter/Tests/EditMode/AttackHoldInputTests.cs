using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class AttackHoldInputTests
    {
        [Test]
        public void LockedInput_CancelsTheAttackHold_ThenClearsOnceReported()
        {
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var go = new GameObject("AttackHoldInput");
            go.SetActive(false);
            var input = go.AddComponent<PlayerCharacterInput>();
            var serialized = new SerializedObject(input);
            serialized.FindProperty("inputGate").objectReferenceValue = gate;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(true);

            gate.PushLock("pause");
            var locked = input.Consume();
            Assert.That(locked.AttackCancelled, Is.True);
            Assert.That(locked.AttackHeld, Is.False);
            Assert.That(locked.MoveX, Is.EqualTo(0f));

            gate.PopLock("pause");
            var reported = input.Consume();
            Assert.That(reported.AttackCancelled, Is.True);

            var cleared = input.Consume();
            Assert.That(cleared.AttackCancelled, Is.False);
            Assert.That(cleared.AttackHeld, Is.False);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(gate);
        }
    }
}
