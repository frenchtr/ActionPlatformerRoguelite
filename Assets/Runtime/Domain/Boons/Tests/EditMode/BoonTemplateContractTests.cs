using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonTemplateContractTests
    {
        [Test]
        public void TemplateContract_HasNoIconOrDisplayText()
        {
            var names = typeof(IBoonTemplate).GetMembers(
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            for (var i = 0; i < names.Length; i++)
            {
                var name = names[i].Name;
                Assert.That(name, Is.Not.EqualTo("Icon"));
                Assert.That(name, Is.Not.EqualTo("DisplayName"));
                Assert.That(name, Is.Not.EqualTo("Description"));
                Assert.That(name, Is.Not.EqualTo("DescribeRank"));
            }
        }

        [Test]
        public void Instance_HoldsTemplateAndRank()
        {
            var template = new FakeTemplate();
            var instance = new BoonInstance(template);

            Assert.That(instance.Template, Is.SameAs(template));
            Assert.That(instance.Rank, Is.EqualTo(0));
            Assert.That(instance.TryRaiseRank(), Is.True);
            Assert.That(instance.Rank, Is.EqualTo(1));
        }

        [Test]
        public void Instance_StopsAtTheRankCap()
        {
            var template = new FakeTemplate { RankCap = 2 };
            var set = new BoonInstanceSet();

            set.Grant(template);
            set.Grant(template);
            var third = set.Grant(template);

            Assert.That(third.Rank, Is.EqualTo(2));
            Assert.That(third.IsAtCap, Is.True);
            Assert.That(set.Owned.Count, Is.EqualTo(1));
        }

        private sealed class FakeTemplate : IBoonTemplate
        {
            public string Id => "fake";

            public BoonKind Kind => BoonKind.StatUpgrade;

            public System.Collections.Generic.IReadOnlyList<TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings.BuildTag> Tags =>
                System.Array.Empty<TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings.BuildTag>();

            public BoonRarity Rarity => BoonRarity.Common;

            public int RankCap { get; set; }

            public BoonRankMode RankMode => BoonRankMode.Additive;

            public System.Collections.Generic.IReadOnlyList<float> RankValues => System.Array.Empty<float>();

            public System.Collections.Generic.IReadOnlyList<TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EffectTemplate> Effects =>
                System.Array.Empty<TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EffectTemplate>();

            public bool IsUnique => false;

            public int MaxStacks => this.RankCap;

            public WeaponOfferFilter WeaponFilter => WeaponOfferFilter.Any;

            public string RequiresBoonId => null;

            public VerbLock RequiresVerb => VerbLock.None;

            public System.Collections.Generic.IReadOnlyList<string> ExcludedIds => System.Array.Empty<string>();

            public TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings.OfferingPrerequisite[] Prerequisites =>
                System.Array.Empty<TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings.OfferingPrerequisite>();

            public bool CanApply(TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.IRunHost host) => true;

            public void Apply(TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.IRunHost host)
            {
            }
        }
    }
}
