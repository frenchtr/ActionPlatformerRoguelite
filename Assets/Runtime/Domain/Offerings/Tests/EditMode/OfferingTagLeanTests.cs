using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingTagLeanTests
    {
        [Test]
        public void NamedAbilityLean_MatchesASkyfallCard()
        {
            var host = new GameObject(nameof(NamedAbilityLean_MatchesASkyfallCard));
            var sympathy = host.AddComponent<DraftSympathyBehaviour>();
            sympathy.Arm(new[] { BuildTag.Skyfall }, System.Array.Empty<BuildTag>());

            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Skyfall }, sympathy), Is.True);
            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Ability }, sympathy), Is.False);
            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Grapple }, sympathy), Is.False);

            Object.DestroyImmediate(host);
        }

        [Test]
        public void StatusLean_MatchesABleedCard()
        {
            var host = new GameObject(nameof(StatusLean_MatchesABleedCard));
            var sympathy = host.AddComponent<DraftSympathyBehaviour>();
            sympathy.Arm(new[] { BuildTag.Bleed }, System.Array.Empty<BuildTag>());

            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Bleed, BuildTag.Weapon }, sympathy), Is.True);
            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Weapon }, sympathy), Is.False);

            Object.DestroyImmediate(host);
        }

        [Test]
        public void Drop_RejectsACardThatAlsoCarriesTheDroppedTag()
        {
            var host = new GameObject(nameof(Drop_RejectsACardThatAlsoCarriesTheDroppedTag));
            var sympathy = host.AddComponent<DraftSympathyBehaviour>();
            sympathy.Arm(new[] { BuildTag.Bleed }, new[] { BuildTag.Weapon });

            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Bleed }, sympathy), Is.True);
            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Bleed, BuildTag.Weapon }, sympathy), Is.False);

            Object.DestroyImmediate(host);
        }

        [Test]
        public void UnarmedSympathy_DoesNotLean()
        {
            var host = new GameObject(nameof(UnarmedSympathy_DoesNotLean));
            var sympathy = host.AddComponent<DraftSympathyBehaviour>();

            Assert.That(OfferingTagLean.Leans(new[] { BuildTag.Skyfall }, sympathy), Is.False);

            Object.DestroyImmediate(host);
        }
    }
}
