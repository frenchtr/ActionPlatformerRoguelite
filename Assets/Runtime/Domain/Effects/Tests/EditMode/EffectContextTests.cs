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
    public class EffectContextTests
    {
        [Test]
        public void Constructor_StoresTicketFields()
        {
            var originator = new GameObject(nameof(Constructor_StoresTicketFields));
            var subject = new object();
            IEffectSource source = new FakeBoon();

            var context = new EffectContext(subject, source, originator, 2.5f, 0.2f);

            Assert.AreSame(subject, context.Subject);
            Assert.AreEqual(source, context.Source);
            Assert.AreSame(originator, context.Originator);
            Assert.AreEqual(2.5f, context.Magnitude, 0.001f);
            Assert.AreEqual(0.2f, context.DeltaTime, 0.001f);

            Object.DestroyImmediate(originator);
        }

        [Test]
        public void Magnitude_DefaultsToOne()
        {
            var constructed = new EffectContext(null, null, null);
            var unset = default(EffectContext);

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
            var context = new EffectContext(gameObject, identity, gameObject);

            Assert.AreSame(identity, context.Source);
            Assert.AreSame(identity, EffectSourceIdentity.Of(gameObject));
            Assert.IsInstanceOf<IGameObjectEffectSource>(context.Source);
            Assert.AreSame(gameObject, ((IGameObjectEffectSource)context.Source).GameObject);

            Object.DestroyImmediate(gameObject);
        }

        [Test]
        public void ConditionContext_StoresSubjectAndDeltaTime()
        {
            var context = new ConditionContext(null, 0.5f);

            Assert.IsNull(context.Subject);
            Assert.AreEqual(0.5f, context.DeltaTime, 0.001f);
        }

        [Test]
        public void Context_DoesNotCarryRank()
        {
            var context = new EffectContext(new object(), null, null);

            Assert.IsFalse(context.HasMagnitude);
            Assert.AreEqual(1f, context.Magnitude, 0.001f);
            Assert.IsNull(typeof(EffectContext).GetProperty("Rank"));
            Assert.IsNull(typeof(EffectContext).GetProperty("RankValue"));
            Assert.IsNull(typeof(EffectContext).GetProperty("HasRankValue"));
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

            public void Apply(ConditionContext context)
            {
            }

            public void Tick(ConditionContext context)
            {
            }

            public void Expire(ConditionContext context)
            {
            }

            public void Dispel(ConditionContext context)
            {
            }

            public void Remove(ConditionContext context)
            {
            }
        }
    }
}
