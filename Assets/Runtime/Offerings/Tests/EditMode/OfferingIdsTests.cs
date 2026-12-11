using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingIdsTests
    {
        [Test]
        public void Of_UsesTheRelicId()
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "EmberHeart";
            SetField(relic, "id", "ember-heart");

            try
            {
                Assert.That(OfferingIds.Of(relic), Is.EqualTo("ember-heart"));
            }
            finally
            {
                Object.DestroyImmediate(relic);
            }
        }

        [Test]
        public void Of_UsesTheEvolutionId()
        {
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = "EmberSlash";
            SetField(evolution, "id", "ember-slash");

            try
            {
                Assert.That(OfferingIds.Of(evolution), Is.EqualTo("ember-slash"));
            }
            finally
            {
                Object.DestroyImmediate(evolution);
            }
        }

        [Test]
        public void Of_UsesTheAssetNameWhenTheOfferingHasNoId()
        {
            var offering = ScriptableObject.CreateInstance<StatUpgradeOffering>();
            offering.name = "MoveSpeed";

            try
            {
                Assert.That(OfferingIds.Of(offering), Is.EqualTo("MoveSpeed"));
            }
            finally
            {
                Object.DestroyImmediate(offering);
            }
        }

        [Test]
        public void Of_FallsBackToTheDisplayName()
        {
            Assert.That(OfferingIds.Of(new NamedOffering("Iron Skin")), Is.EqualTo("Iron Skin"));
        }

        [Test]
        public void Of_Null_IsEmpty()
        {
            Assert.That(OfferingIds.Of(null), Is.EqualTo(string.Empty));
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class NamedOffering : IOffering
        {
            public NamedOffering(string displayName)
            {
                this.DisplayName = displayName;
            }

            public string DisplayName { get; }

            public string Description => this.DisplayName;

            public Sprite Icon => null;

            public OfferingKind Kind => OfferingKind.Sustain;

            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

            public bool CanOffer(IRunHost host) => true;

            public void Apply(IRunHost host)
            {
            }
        }
    }
}
