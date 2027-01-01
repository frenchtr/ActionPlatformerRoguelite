using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class EffectPayloadTests
    {
        [Test]
        public void Constructor_StoresTicketFields()
        {
            var originator = new GameObject(nameof(Constructor_StoresTicketFields));
            var subject = new object();
            var source = EffectSource.FromBoon(new FakeBoon());

            var payload = new EffectPayload(subject, source, originator, 2.5f, 0.2f);

            Assert.AreSame(subject, payload.Subject);
            Assert.AreEqual(source, payload.Source);
            Assert.AreSame(originator, payload.Originator);
            Assert.AreEqual(2.5f, payload.Magnitude, 0.001f);
            Assert.AreEqual(0.2f, payload.DeltaTime, 0.001f);

            Object.DestroyImmediate(originator);
        }

        [Test]
        public void Magnitude_DefaultsToOne()
        {
            var constructed = new EffectPayload(null, EffectSource.None, null);
            var unset = default(EffectPayload);

            Assert.AreEqual(1f, constructed.Magnitude, 0.001f);
            Assert.AreEqual(1f, unset.Magnitude, 0.001f);
        }

        [Test]
        public void SourceMarker_WrapsBoonAbilityWeaponAndCondition()
        {
            var abilityObject = new GameObject(nameof(SourceMarker_WrapsBoonAbilityWeaponAndCondition));
            var ability = abilityObject.AddComponent<Ability>();
            var weaponObject = new GameObject("weapon");
            var weapon = weaponObject.AddComponent<WeaponModule>();
            var boon = new FakeBoon();
            var condition = new FakeCondition();

            var boonSource = EffectSource.FromBoon(boon);
            var abilitySource = EffectSource.FromAbility(ability);
            var weaponSource = EffectSource.FromWeapon(weapon);
            var conditionSource = EffectSource.FromCondition(condition);

            Assert.AreEqual(EffectSourceKind.Boon, boonSource.Kind);
            Assert.AreSame(boon, boonSource.Value);
            Assert.AreEqual(EffectSourceKind.Ability, abilitySource.Kind);
            Assert.AreSame(ability, abilitySource.Value);
            Assert.AreEqual(EffectSourceKind.Weapon, weaponSource.Kind);
            Assert.AreSame(weapon, weaponSource.Value);
            Assert.AreEqual(EffectSourceKind.Condition, conditionSource.Kind);
            Assert.AreSame(condition, conditionSource.Value);

            Object.DestroyImmediate(abilityObject);
            Object.DestroyImmediate(weaponObject);
        }

        [Test]
        public void OldPayloads_StillConstruct()
        {
            var situation = new EffectSituation(new object(), new object(), 3f);
            var context = new EffectContext
            {
                Source = null,
                Target = null,
                DeltaTime = 0.5f,
                Condition = null,
            };

            Assert.IsTrue(situation.HasRankValue);
            Assert.AreEqual(3f, situation.RankValue, 0.001f);
            Assert.AreEqual(0.5f, context.DeltaTime, 0.001f);
        }

        private sealed class FakeBoon : IBoon
        {
            public string Id => "fake-boon";

            public string DisplayName => "Fake Boon";

            public string Description => string.Empty;

            public Sprite Icon => null;

            public BoonKind Kind => BoonKind.Relic;

            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

            public bool CanApply(IRunHost host) => true;

            public void Apply(IRunHost host)
            {
            }
        }

        private sealed class FakeCondition : ICondition
        {
            public string TemplateId => "fake";

            public IConditionTemplate Template => null;

            public float RemainingDuration { get; set; }

            public void OnApplied(EffectContext context)
            {
            }

            public void OnTicked(EffectContext context)
            {
            }

            public void OnExpired(EffectContext context)
            {
            }

            public void OnDispelled(EffectContext context)
            {
            }

            public void OnRemoved(EffectContext context)
            {
            }
        }
    }
}
