using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Editor validation for missing card bindings and bad placeholder indexes.
    /// </summary>
    public static class CardTextValidator
    {
        [MenuItem("Action Platformer/Validate Card Text Bindings")]
        public static void ValidateAll()
        {
            var errors = CollectErrors();
            if (errors.Count == 0)
            {
                Debug.Log("Card text bindings are valid.");
                return;
            }

            for (var i = 0; i < errors.Count; i++)
            {
                Debug.LogError(errors[i]);
            }
        }

        public static List<string> CollectErrors()
        {
            var errors = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:BoonPresentation"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(path);
                Validate(
                    path,
                    presentation.Description,
                    presentation.Bindings,
                    presentation.Effects.Count,
                    errors);
                Validate(
                    path + " rank",
                    presentation.RankTextFormat,
                    presentation.RankBindings,
                    presentation.Effects.Count,
                    errors);
                if (!string.IsNullOrEmpty(presentation.RankDescriptionFormat))
                {
                    Validate(
                        path + " rank description",
                        presentation.RankDescriptionFormat,
                        presentation.RankBindings.Count > 0
                            ? presentation.RankBindings
                            : presentation.Bindings,
                        presentation.Effects.Count,
                        errors);
                }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:RelicDefinition"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
                if (relic.Bindings.Count == 0 && relic.RankBindings.Count == 0)
                {
                    continue;
                }

                Validate(path, relic.Description, relic.Bindings, relic.Effects.Count, errors);
                if (!string.IsNullOrEmpty(relic.RankDescriptionFormat))
                {
                    Validate(
                        path + " rank description",
                        relic.RankDescriptionFormat,
                        relic.RankBindings.Count > 0 ? relic.RankBindings : relic.Bindings,
                        relic.Effects.Count,
                        errors);
                }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:HealOffering"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var heal = AssetDatabase.LoadAssetAtPath<HealOffering>(path);
                if (heal.Bindings.Count == 0)
                {
                    continue;
                }

                Validate(path, heal.Description, heal.Bindings, heal.Effects.Count, errors);
            }

            foreach (var guid in AssetDatabase.FindAssets("t:AbilityPresentation"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var presentation = AssetDatabase.LoadAssetAtPath<AbilityPresentation>(path);
                Validate(path, presentation.Description, presentation.Bindings, 0, errors);
            }

            return errors;
        }

        public static bool Validate(
            string path,
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            int effectCount,
            List<string> errors)
        {
            if (CardTextResolver.TryValidate(template, bindings, effectCount, out var error))
            {
                return true;
            }

            errors.Add(path + ": " + error);
            return false;
        }
    }
}
