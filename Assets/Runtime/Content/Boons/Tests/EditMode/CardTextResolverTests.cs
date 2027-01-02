using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class CardTextResolverTests
    {
        private const string QuickcastPath = "Assets/Runtime/Content/Offerings/Quickcast.asset";
        private const string QuickcastPresentationPath =
            "Assets/Runtime/Content/Boons/Quickcast Presentation.asset";
        private const string HonedBladePath = "Assets/Runtime/Content/Offerings/Honed Blade.asset";
        private const string LaceratePath = "Assets/Runtime/Content/Offerings/Lacerate.asset";
        private const string HealPath = "Assets/Runtime/Content/Offerings/Healing Draught.asset";
        private const string DeepFocusPath = "Assets/Runtime/Content/Boons/Relics/Deep Focus.asset";
        private const string AegisPath = "Assets/Runtime/Content/Boons/Relics/Aegis.asset";
        private const string SmitePath = "Assets/Runtime/Content/Boons/Relics/Smite.asset";
        private const string CatalogPath =
            "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset";
        private const string SkyfallPresentationPath =
            "Assets/Runtime/Content/Abilities/Skyfall Presentation.asset";

        [Test]
        public void Resolve_FillsThePlaceholderFromTheBoundEffect()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(QuickcastPath);
            var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(QuickcastPresentationPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(presentation, Is.Not.Null);
            Assert.That(presentation.Description, Is.EqualTo("Ability cooldown is {0} seconds shorter."));
            Assert.That(presentation.Description, Does.Not.Contain("0.15"));

            var context = new CardTextContext { Effects = presentation.Effects, Rank = 1 };
            var resolved = CardTextResolver.ResolvePlain(
                presentation.Description,
                presentation.Bindings,
                context);

            Assert.That(resolved, Is.EqualTo("Ability cooldown is 0.15 seconds shorter."));
        }

        [Test]
        public void Resolve_AppliesPercentIntegerAndDefaultFormats()
        {
            var cooldown = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            SetField(cooldown, "amount", 0.15f);
            var tap = ScriptableObject.CreateInstance<AddTapDamageFractionEffectTemplate>();
            SetField(tap, "amount", 0.1f);
            var context = new CardTextContext
            {
                Effects = new EffectTemplate[] { cooldown, tap },
                Rank = 2,
            };

            var plain = CardValueBinding.Effect(0, 0, "0.##");
            var percent = CardValueBinding.Effect(1, 1, "percent");
            var rank = CardValueBinding.RankNumber(2);

            Assert.That(
                CardTextResolver.ResolvePlain("{0}", new[] { plain }, context),
                Is.EqualTo("0.15"));
            Assert.That(
                CardTextResolver.ResolvePlain("{1}", new[] { percent }, context),
                Is.EqualTo("10"));
            Assert.That(
                CardTextResolver.ResolvePlain("{2}", new[] { rank }, context),
                Is.EqualTo("2"));

            Object.DestroyImmediate(cooldown);
            Object.DestroyImmediate(tap);
        }

        [Test]
        public void Resolve_EmitsColorAndSpriteRichText()
        {
            var cooldown = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            SetField(cooldown, "amount", 0.2f);
            var binding = CardValueBinding.Effect(0, 0, "0.##", icon: "ability-power");
            var context = new CardTextContext { Effects = new EffectTemplate[] { cooldown } };

            var resolved = CardTextResolver.Resolve("Cooldown {0}.", new[] { binding }, context);

            Assert.That(resolved, Does.Contain("<sprite name=\"ability-power\">"));
            Assert.That(resolved, Does.Contain("<color=#F0D27A>0.2</color>"));
            Assert.That(CardTextResolver.StripRichText(resolved), Is.EqualTo("Cooldown 0.2."));

            Object.DestroyImmediate(cooldown);
        }

        [Test]
        public void Resolve_MissingBinding_ShowsQuestionMarkAndWarnsOnce()
        {
            LogAssert.Expect(
                LogType.Warning,
                "Card text placeholder {0} could not be resolved in: Value {0} and {1}.");

            var resolved = CardTextResolver.Resolve(
                "Value {0} and {1}.",
                System.Array.Empty<CardValueBinding>(),
                new CardTextContext());

            Assert.That(resolved, Is.EqualTo("Value ? and ?."));
        }

        [Test]
        public void TryValidate_CatchesMissingBindingsAndBadEffectIndexes()
        {
            Assert.That(
                CardTextResolver.TryValidate(
                    "Need {0}.",
                    System.Array.Empty<CardValueBinding>(),
                    1,
                    out var missing),
                Is.False);
            Assert.That(missing, Does.Contain("Missing binding"));

            var badIndex = CardValueBinding.Effect(0, 3);
            Assert.That(
                CardTextResolver.TryValidate("Need {0}.", new[] { badIndex }, 1, out var bad),
                Is.False);
            Assert.That(bad, Does.Contain("effect index 3"));
        }

        [Test]
        public void RankText_UsesTheSameBindingSystem()
        {
            var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(QuickcastPresentationPath);
            Assert.That(presentation, Is.Not.Null);
            Assert.That(presentation.RankBindings.Count, Is.GreaterThan(0));
            Assert.That(presentation.RankText(2), Is.EqualTo("Rank 2"));
        }

        [Test]
        public void OfferingCard_ShowsTheStatChangeAndTheRealChangeAfterModifiers()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(HonedBladePath);
            Assert.That(template, Is.Not.Null);

            var player = new GameObject(nameof(OfferingCard_ShowsTheStatChangeAndTheRealChangeAfterModifiers));
            try
            {
                var graph = player.AddComponent<PlayerStatGraphBehaviour>();
                graph.SetAttackPowerBase(30f);
                var view = BoonViews.ForChoice(OfferingChoice.FromBoon(template, 1), graph);

                Assert.That(CardTextResolver.StripRichText(view.Description), Does.Contain("Weapon damage +3"));
                Assert.That(view.Description, Does.Contain("Attack Power 30 -> 33"));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void LacerateCard_ReadsTheBleedKeywordChangeFromTheEffect()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(LaceratePath);
            Assert.That(template, Is.Not.Null);

            var graph = new PlayerStatGraph();
            var view = BoonViews.ForChoice(OfferingChoice.FromBoon(template, 1), graph);
            var plain = CardTextResolver.StripRichText(view.Description);

            Assert.That(plain, Does.Contain("Bleed deals 2 more damage per second."));
            Assert.That(plain, Does.Contain("Bleed 0 -> 2"));
        }

        [Test]
        public void HealAndRelicCards_ReadLiveEffectNumbers()
        {
            var heal = AssetDatabase.LoadAssetAtPath<HealOffering>(HealPath);
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(DeepFocusPath);
            Assert.That(heal, Is.Not.Null);
            Assert.That(relic, Is.Not.Null);

            var healView = BoonViews.ForChoice(OfferingChoice.FromHeal(heal));
            var relicView = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1));

            Assert.That(CardTextResolver.StripRichText(healView.Description), Is.EqualTo("Restore 12 health."));
            Assert.That(
                CardTextResolver.StripRichText(relicView.Description),
                Does.Contain("Ability cooldown is 0.2 seconds shorter."));
        }

        [Test]
        public void AegisRankText_ReadsTheRankValueBinding()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);

            var rankOne = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1));
            var rankThree = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 3));

            Assert.That(
                CardTextResolver.StripRichText(rankOne.Description),
                Is.EqualTo("While you have mana, 10% of each hit is paid from mana."));
            Assert.That(
                CardTextResolver.StripRichText(rankThree.Description),
                Is.EqualTo("While you have mana, 50% of each hit is paid from mana."));
        }

        [Test]
        public void AbilityCard_ShowsLiveDamageRadiusAndScalingIcons()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(CatalogPath);
            var presentation = AssetDatabase.LoadAssetAtPath<AbilityPresentation>(SkyfallPresentationPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(presentation, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Skyfall, out var entry), Is.True);

            var graph = new PlayerStatGraph();
            graph.SetAbilityPowerBase(55f);
            graph.SetAbilityRadiusBase(2.2f);
            var context = new CardTextContext
            {
                Stats = graph,
                AbilityScaling = presentation.FindScaling(catalog),
                AuthoredRadius = presentation.AuthoredRadius,
            };

            var resolved = CardTooltipBuilder.ForAbility(entry, catalog, context);
            var plain = CardTextResolver.StripRichText(resolved);

            Assert.That(resolved, Does.Contain("<sprite name=\"ability-power\">"));
            Assert.That(resolved, Does.Contain("<sprite name=\"ability-radius\">"));
            Assert.That(plain, Is.EqualTo("Leave the floor, pick a landing, plunge, and hold a superhero landing that blasts foes away for 55 damage in a 2.8 radius."));
        }

        [Test]
        public void SmiteCard_KeepsTheAuthoredRuleText()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(SmitePath);
            Assert.That(relic, Is.Not.Null);
            Assert.That(relic.Bindings.Count, Is.EqualTo(0));

            var view = BoonViews.ForChoice(OfferingChoice.FromBoon(relic, 1));
            Assert.That(view.Description, Does.Contain("spends 20 mana"));
            Assert.That(view.Description, Does.Contain("triple damage"));
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(
                name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
