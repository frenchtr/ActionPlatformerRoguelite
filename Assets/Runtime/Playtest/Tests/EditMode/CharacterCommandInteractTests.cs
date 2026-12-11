using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class CharacterCommandInteractTests
    {
        [Test]
        public void TryTakeInteract_LatchesUntilTaken()
        {
            var go = new GameObject("source");
            try
            {
                var source = go.AddComponent<InteractLatchStub>();
                source.Next = new CharacterCommand { InteractDown = true };

                source.Consume();
                Assert.That(source.TryTakeInteract(), Is.True);
                Assert.That(source.TryTakeInteract(), Is.False);

                source.Next = default;
                source.Consume();
                Assert.That(source.TryTakeInteract(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TryTakeInteract_ExpiresWhenUntaken()
        {
            var go = new GameObject("source");
            try
            {
                var source = go.AddComponent<InteractLatchStub>();
                source.Next = new CharacterCommand { InteractDown = true };
                source.Consume();

                source.Next = default;
                source.Consume();
                source.Consume();
                source.Consume();

                Assert.That(source.TryTakeInteract(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TryTakeInteract_SurvivesBriefGapBeforeTake()
        {
            var go = new GameObject("source");
            try
            {
                var source = go.AddComponent<InteractLatchStub>();
                source.Next = new CharacterCommand { InteractDown = true };
                source.Consume();

                source.Next = default;
                source.Consume();

                Assert.That(source.TryTakeInteract(), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
