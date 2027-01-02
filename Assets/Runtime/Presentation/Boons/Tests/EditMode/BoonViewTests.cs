using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonViewTests
    {
        [Test]
        public void View_HoldsIconNameDescriptionAndRankText()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Quickcast.asset");
            Assert.That(template, Is.Not.Null);
            Assert.That(BoonViews.TryCreate(template, 2, out var view), Is.True);
            Assert.That(view.DisplayName, Is.EqualTo("Quickcast"));
            Assert.That(
                CardTextResolver.StripRichText(view.Description),
                Is.EqualTo("Ability cooldown is 0.15 seconds shorter."));
            Assert.That(view.Icon, Is.Not.Null);
            Assert.That(CardTextResolver.StripRichText(view.RankText), Is.EqualTo("Rank 2"));
        }

        [Test]
        public void OfferingChoice_UsesThePresentationView()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Quickcast.asset");
            var choice = OfferingChoice.FromBoon(template, 1);
            var view = BoonViews.ForChoice(choice);
            Assert.That(view.DisplayName, Is.EqualTo("Quickcast"));
            Assert.That(view.Icon, Is.Not.Null);
            Assert.That(choice.Icon, Is.Null);
        }

        [Test]
        public void GameplayTemplate_DoesNotExposePresentationMembers()
        {
            Assert.That(typeof(IBoonTemplate).GetProperty("Icon"), Is.Null);
            Assert.That(typeof(IBoonTemplate).GetProperty("DisplayName"), Is.Null);
            Assert.That(typeof(BoonView).GetProperty("Icon"), Is.Not.Null);
            Assert.That(typeof(BoonView).GetProperty("DisplayName"), Is.Not.Null);
            Assert.That(typeof(BoonView).GetProperty("Description"), Is.Not.Null);
            Assert.That(typeof(BoonView).GetProperty("RankText"), Is.Not.Null);
        }
    }
}
