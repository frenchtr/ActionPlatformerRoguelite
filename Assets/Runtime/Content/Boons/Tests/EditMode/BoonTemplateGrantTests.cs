using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonTemplateGrantTests
    {
        private const string QuickcastPath = "Assets/Runtime/Content/Offerings/Quickcast.asset";
        private const string PresentationPath = "Assets/Runtime/Content/Boons/Quickcast Presentation.asset";
        private const string EvokerPath = "Assets/Runtime/Content/Offerings/Evoker.asset";

        [Test]
        public void Quickcast_IsATemplateWithoutAuthoredDisplayFields()
        {
            var template = LoadTemplate();
            Assert.That(template, Is.InstanceOf<IBoonTemplate>());
            Assert.That(template.Kind, Is.EqualTo(BoonKind.AbilityUpgrade));
            Assert.That(template.RankCap, Is.EqualTo(3));
            Assert.That(template.Effects.Count, Is.EqualTo(1));
            Assert.That(template.Effects[0], Is.InstanceOf<ReduceAbilityCooldownEffectTemplate>());
            Assert.That(template.Icon, Is.Null);
            Assert.That(template.Description, Is.Empty);
        }

        [Test]
        public void OtherCards_StayOnTheOldOfferingClasses()
        {
            var evoker = AssetDatabase.LoadAssetAtPath<AbilityCooldownBoon>(EvokerPath);
            Assert.That(evoker, Is.Not.Null);
            Assert.That(evoker, Is.Not.InstanceOf<BoonTemplate>());
            Assert.That(evoker.DisplayName, Is.EqualTo("Evoker"));
        }

        [Test]
        public void Quickcast_CanBeOfferedTakenStackedToCapAndGranted()
        {
            var template = LoadTemplate();
            var loadout = new AbilityLoadout(3.5f);
            var taken = new TakenBoonBehaviourHost();
            var host = taken.Host.With<IAbilityLoadout>(loadout);
            var bus = new SignalBus();
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            BoonGrantedSignal? granted = null;
            bus.Subscribe<BoonGrantedSignal>(signal => granted = signal);

            var provider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            SetField(provider, "kind", BoonKind.AbilityUpgrade);
            SetField(provider, "offerings", new ScriptableObject[] { template });
            var offered = new List<IBoon>();
            provider.CollectBoons(host, offered);
            Assert.That(offered, Does.Contain(template));

            try
            {
                Assert.That(
                    rewards.Grant(OfferingChoice.FromBoon(template), host, RunChoiceSource.Offering, bus),
                    Is.True);
                Assert.That(taken.Instances.Rank(template), Is.EqualTo(1));
                Assert.That(loadout.CooldownDuration, Is.EqualTo(3.35f).Within(0.001f));
                Assert.That(granted.HasValue, Is.True);
                Assert.That(granted.Value.DisplayName, Is.EqualTo("Quickcast"));
                Assert.That(granted.Value.Icon, Is.Not.Null);
                Assert.That(granted.Value.Rank, Is.EqualTo(1));

                rewards.Grant(template, host, RunChoiceSource.Shop, bus);
                rewards.Grant(template, host, RunChoiceSource.Offering, bus);
                Assert.That(taken.Instances.Rank(template), Is.EqualTo(3));
                Assert.That(template.CanApply(host), Is.False);
                Assert.That(loadout.CooldownDuration, Is.EqualTo(3.05f).Within(0.001f));

                rewards.Grant(template, host, RunChoiceSource.Offering, bus);
                Assert.That(taken.Instances.Rank(template), Is.EqualTo(3));
                Assert.That(loadout.CooldownDuration, Is.EqualTo(3.05f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(provider);
                Object.DestroyImmediate(rewards);
                taken.Dispose();
            }
        }

        [Test]
        public void PresentationAsset_HoldsQuickcastCardText()
        {
            var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(PresentationPath);
            var template = LoadTemplate();
            Assert.That(presentation, Is.Not.Null);
            Assert.That(presentation.Template, Is.SameAs(template));
            Assert.That(presentation.DisplayName, Is.EqualTo("Quickcast"));
            Assert.That(presentation.Description, Is.EqualTo("Ability cooldown is 0.15 seconds shorter."));
            Assert.That(presentation.Icon, Is.Not.Null);
            Assert.That(presentation.RankText(2), Is.EqualTo("Rank 2"));
        }

        private static BoonTemplate LoadTemplate()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(QuickcastPath);
            Assert.That(template, Is.Not.Null, QuickcastPath);
            return template;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(
                name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(target, value);
        }

        private sealed class TakenBoonBehaviourHost
        {
            private readonly GameObject root;

            public TakenBoonBehaviourHost()
            {
                this.root = new GameObject("boon-template-host");
                this.Taken = this.root.AddComponent<TakenBoonBehaviour>();
                this.Host = new Host()
                    .With<IBoonStacks>(this.Taken)
                    .With<IBoonInstances>(this.Taken)
                    .With<ITakenBoons>(this.Taken);
            }

            public TakenBoonBehaviour Taken { get; }

            public IBoonInstances Instances => this.Taken;

            public Host Host { get; }

            public void Dispose()
            {
                Object.DestroyImmediate(this.root);
            }
        }

        private sealed class AbilityLoadout : IAbilityLoadout
        {
            public AbilityLoadout(float duration)
            {
                this.CooldownDuration = duration;
            }

            public IAbilityCooldown Cooldown => null;

            public float CooldownDuration { get; private set; }

            public IStat Damage => null;

            public IStat Radius => null;

            public bool IsEvolved => false;

            public void SetCooldownDuration(float duration)
            {
                this.CooldownDuration = duration;
            }

            public void Evolve(float cooldownReduction)
            {
            }

            public void ReduceCost(float amount)
            {
            }

            public float GetAbilityCostAmount() => 0f;

            public void Reset()
            {
            }

            public void ConvertManaCostToHealthCost()
            {
            }

            public void SetSpendsHealthInsteadOfMana(bool spendHealth)
            {
            }
        }

        private sealed class Host : IRunHost
        {
            private readonly Dictionary<System.Type, object> map = new();

            public Host With<T>(T capability) where T : class
            {
                this.map[typeof(T)] = capability;
                return this;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.map.TryGetValue(typeof(T), out var value) && value is T typed)
                {
                    capability = typed;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
