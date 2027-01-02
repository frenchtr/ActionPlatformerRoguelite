using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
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
        public void OtherCards_UseTheTemplateAndPresentationView()
        {
            var evoker = AssetDatabase.LoadAssetAtPath<BoonTemplate>(EvokerPath);
            Assert.That(evoker, Is.Not.Null);
            Assert.That(evoker, Is.InstanceOf<IBoonTemplate>());
            Assert.That(evoker.Kind, Is.EqualTo(BoonKind.AbilityUpgrade));
            Assert.That(BoonPresentationIndex.TryGet(evoker, out var presentation), Is.True);
            Assert.That(presentation.DisplayName, Is.EqualTo("Evoker"));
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
        public void EveryOfferingCard_UsesTheTemplatePresentationAndEffectList()
        {
            var guids = AssetDatabase.FindAssets("t:BoonTemplate", new[] { "Assets/Runtime/Content/Offerings" });
            Assert.That(guids.Length, Is.GreaterThan(1));
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(path);
                Assert.That(template, Is.Not.Null, path);
                Assert.That(template.Effects.Count, Is.GreaterThan(0), path);
                Assert.That(template.Icon, Is.Null, path);
                Assert.That(template.Description, Is.Empty, path);
                Assert.That(BoonPresentationIndex.TryGet(template, out var presentation), Is.True, path);
                Assert.That(presentation.DisplayName, Is.EqualTo(template.name), path);
                Assert.That(presentation.Icon, Is.Not.Null, path);
                Assert.That(BoonViews.TryCreate(template, 1, out var view), Is.True, path);
                Assert.That(view.DisplayName, Is.EqualTo(presentation.DisplayName), path);
            }
        }

        [Test]
        public void RelicCards_StayOnTheRelicPath()
        {
            var hemorrhage = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Hemorrhage.asset");
            Assert.That(hemorrhage, Is.Not.Null);
            Assert.That(hemorrhage, Is.Not.InstanceOf<BoonTemplate>());
            Assert.That(hemorrhage, Is.InstanceOf<IRelic>());
        }

        [Test]
        public void OfferingCards_AuthorKindOnTheTemplate()
        {
            Assert.That(
                AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Honed Blade.asset").Kind,
                Is.EqualTo(BoonKind.WeaponUpgrade));
            Assert.That(
                AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Evoker.asset").Kind,
                Is.EqualTo(BoonKind.AbilityUpgrade));
            Assert.That(
                AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Ironhide.asset").Kind,
                Is.EqualTo(BoonKind.MaxHealth));
            Assert.That(
                AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Scout.asset").Kind,
                Is.EqualTo(BoonKind.StatUpgrade));
        }

        [Test]
        public void PrerequisiteCards_RequireTheirRelicByAssetIdentity()
        {
            var lacerate = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Lacerate.asset");
            var overcharge = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Overcharge.asset");
            var reach = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Hunter's Reach.asset");
            var hemorrhage = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Hemorrhage.asset");
            var manaStrike = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Mana Strike.asset");
            var quarry = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Hunter's Mark.asset");

            Assert.That(lacerate.RequiresBoon, Is.SameAs(hemorrhage));
            Assert.That(overcharge.RequiresBoon, Is.SameAs(manaStrike));
            Assert.That(reach.RequiresBoon, Is.SameAs(quarry));

            var inventory = new RelicInventory();
            var host = new Host().With<IRelicInventory>(inventory);
            Assert.That(lacerate.CanApply(host), Is.False);
            Assert.That(inventory.TryAdd(hemorrhage), Is.True);
            Assert.That(lacerate.CanApply(host), Is.True);

            var other = ScriptableObject.CreateInstance<RelicDefinition>();
            other.name = "nicked";
            SetField(other, "id", "nicked");
            var decoyInventory = new RelicInventory();
            decoyInventory.TryAdd(other);
            var decoyHost = new Host().With<IRelicInventory>(decoyInventory);
            Assert.That(lacerate.CanApply(decoyHost), Is.False);
            Object.DestroyImmediate(other);
        }

        [Test]
        public void MigratedCard_CanBeOfferedTakenAndStacked()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                "Assets/Runtime/Content/Offerings/Scout.asset");
            var taken = new TakenBoonBehaviourHost();
            var bus = new SignalBus();
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            try
            {
                Assert.That(
                    rewards.Grant(OfferingChoice.FromBoon(template), taken.Host, RunChoiceSource.Offering, bus),
                    Is.True);
                Assert.That(taken.Instances.Rank(template), Is.EqualTo(1));
                rewards.Grant(template, taken.Host, RunChoiceSource.Shop, bus);
                Assert.That(taken.Instances.Rank(template), Is.EqualTo(2));
            }
            finally
            {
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
            Assert.That(presentation.Description, Is.EqualTo("Ability cooldown is {0} seconds shorter."));
            Assert.That(presentation.Bindings.Count, Is.EqualTo(1));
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
