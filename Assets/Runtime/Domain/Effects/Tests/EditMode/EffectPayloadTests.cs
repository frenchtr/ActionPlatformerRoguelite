using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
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
            IEffectSource source = new FakeBoon();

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
            var constructed = new EffectPayload(null, null, null);
            var unset = default(EffectPayload);

            Assert.AreEqual(1f, constructed.Magnitude, 0.001f);
            Assert.AreEqual(1f, unset.Magnitude, 0.001f);
        }

        [Test]
        public void SourceMarker_UsesBoonAbilityWeaponAndCondition()
        {
            var abilityObject = new GameObject(nameof(SourceMarker_UsesBoonAbilityWeaponAndCondition));
            var ability = abilityObject.AddComponent<Ability>();
            var weaponObject = new GameObject("weapon");
            var weapon = weaponObject.AddComponent<WeaponModule>();
            var boon = new FakeBoon();
            var condition = new FakeCondition();

            IEffectSource boonSource = boon;
            IEffectSource abilitySource = ability;
            IEffectSource weaponSource = weapon;
            IEffectSource conditionSource = condition;

            Assert.IsInstanceOf<IBoon>(boonSource);
            Assert.AreSame(boon, boonSource);
            Assert.IsInstanceOf<Ability>(abilitySource);
            Assert.AreSame(ability, abilitySource);
            Assert.IsInstanceOf<IEquippedWeapon>(weaponSource);
            Assert.AreSame(weapon, weaponSource);
            Assert.IsInstanceOf<ICondition>(conditionSource);
            Assert.AreSame(condition, conditionSource);

            Object.DestroyImmediate(abilityObject);
            Object.DestroyImmediate(weaponObject);
        }

        [Test]
        public void GameObjectSource_UsesIdentityComponent()
        {
            var gameObject = new GameObject(nameof(GameObjectSource_UsesIdentityComponent));
            var identity = EffectSourceIdentity.Of(gameObject);
            var payload = new EffectPayload(gameObject, identity, gameObject);

            Assert.AreSame(identity, payload.Source);
            Assert.AreSame(identity, EffectSourceIdentity.Of(gameObject));
            Assert.IsInstanceOf<IGameObjectEffectSource>(payload.Source);
            Assert.AreSame(gameObject, ((IGameObjectEffectSource)payload.Source).GameObject);

            Object.DestroyImmediate(gameObject);
        }

        [Test]
        public void ConditionPayload_StoresSubjectAndDeltaTime()
        {
            var payload = new ConditionPayload(null, 0.5f);

            Assert.IsNull(payload.Subject);
            Assert.AreEqual(0.5f, payload.DeltaTime, 0.001f);
        }

        [Test]
        public void Payload_DoesNotCarryRank()
        {
            var payload = new EffectPayload(new object(), null, null);

            Assert.IsFalse(payload.HasMagnitude);
            Assert.AreEqual(1f, payload.Magnitude, 0.001f);
            Assert.IsNull(typeof(EffectPayload).GetProperty("Rank"));
            Assert.IsNull(typeof(EffectPayload).GetProperty("RankValue"));
            Assert.IsNull(typeof(EffectPayload).GetProperty("HasRankValue"));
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
            public IConditionTemplate Template => null;

            public object Source => null;

            public GameObject Originator => null;

            public float Magnitude { get; set; } = 1f;

            public float Time { get; set; }

            public void Apply(ConditionPayload payload)
            {
            }

            public void Tick(ConditionPayload payload)
            {
            }

            public void Expire(ConditionPayload payload)
            {
            }

            public void Dispel(ConditionPayload payload)
            {
            }

            public void Remove(ConditionPayload payload)
            {
            }
        }
    }
}
