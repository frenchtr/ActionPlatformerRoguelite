using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Boons.Relics
{
    /// <summary>
    /// Turns the legacy relic effect switch into EffectTemplate sub-assets.
    /// Safe to run more than once: relics that already reference templates are left alone,
    /// and relics whose script no longer serializes <c>effectType</c> are skipped.
    /// </summary>
    public static class RelicEffectMigrator
    {
        private const int IncreaseMaximumHealth = 0;
        private const int IncreaseWeaponDamage = 1;
        private const int ReduceAbilityCooldown = 2;
        private const int ApplyConditionOnKill = 3;
        private const int AbilitiesSpendHealthInsteadOfMana = 4;
        private const int EnableDashContactDamage = 5;
        private const int ManaBarrier = 6;

        [MenuItem("Action Platformer/Relics/Migrate Effects To Templates")]
        public static void MigrateAll()
        {
            var guids = AssetDatabase.FindAssets("t:RelicDefinition");
            var migrated = 0;
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (Migrate(path))
                {
                    migrated++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[RelicEffectMigrator] Migrated {migrated} relic asset(s).");
        }

        public static bool Migrate(string path)
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            if (relic == null || relic.Effects.Count > 0)
            {
                return false;
            }

            var serialized = new SerializedObject(relic);
            var effectType = serialized.FindProperty("effectType");
            var amount = serialized.FindProperty("amount");
            if (effectType == null || amount == null)
            {
                return false;
            }

            var created = CreateTemplates(
                relic,
                effectType.intValue,
                amount.floatValue,
                serialized.FindProperty("conditionOnKill")?.objectReferenceValue as ConditionTemplate,
                serialized.FindProperty("acquiredCondition")?.objectReferenceValue as ConditionTemplate);
            if (created.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < created.Count; i++)
            {
                AssetDatabase.AddObjectToAsset(created[i], relic);
            }

            var effects = serialized.FindProperty("effects");
            effects.arraySize = created.Count;
            for (var i = 0; i < created.Count; i++)
            {
                effects.GetArrayElementAtIndex(i).objectReferenceValue = created[i];
            }

            ClearLegacy(serialized, "effectType");
            ClearLegacy(serialized, "amount");
            ClearLegacy(serialized, "conditionOnKill");
            ClearLegacy(serialized, "acquiredCondition");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(relic);
            return true;
        }

        private static List<EffectTemplate> CreateTemplates(
            RelicDefinition relic,
            int effectType,
            float amount,
            ConditionTemplate conditionOnKill,
            ConditionTemplate acquiredCondition)
        {
            var created = new List<EffectTemplate>();
            switch (effectType)
            {
                case IncreaseMaximumHealth:
                    created.Add(ModifyStat(relic, EffectStatTarget.MaximumHealth, amount));
                    created.Add(Heal(relic, amount));
                    break;
                case IncreaseWeaponDamage:
                    created.Add(ModifyStat(relic, EffectStatTarget.WeaponDamage, amount));
                    break;
                case ReduceAbilityCooldown:
                    created.Add(Cooldown(relic, amount));
                    break;
                case ApplyConditionOnKill:
                    created.Add(RegisterOnKill(relic, conditionOnKill));
                    break;
                case AbilitiesSpendHealthInsteadOfMana:
                    created.Add(ScriptableObject.CreateInstance<ConvertAbilityCostToHealthEffectTemplate>());
                    created[0].name = $"{relic.name} Health Cost";
                    break;
                case EnableDashContactDamage:
                    created.Add(Dash(relic, amount));
                    break;
                case ManaBarrier:
                    created.Add(Barrier(relic, acquiredCondition));
                    break;
            }

            return created;
        }

        private static ModifyStatEffectTemplate ModifyStat(
            RelicDefinition relic,
            EffectStatTarget target,
            float amount)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            template.name = target == EffectStatTarget.MaximumHealth
                ? $"{relic.name} Max Health"
                : $"{relic.name} Weapon Damage";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("statTarget").intValue = (int)target;
            serialized.FindProperty("mode").intValue = (int)ModifierStackingMode.Additive;
            serialized.FindProperty("value").floatValue = amount;
            serialized.FindProperty("fallbackGroupPriority").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static HealEffectTemplate Heal(RelicDefinition relic, float amount)
        {
            var template = ScriptableObject.CreateInstance<HealEffectTemplate>();
            template.name = $"{relic.name} Heal";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("amount").floatValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static ReduceAbilityCooldownEffectTemplate Cooldown(RelicDefinition relic, float amount)
        {
            var template = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            template.name = $"{relic.name} Cooldown";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("amount").floatValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static RegisterConditionOnKillEffectTemplate RegisterOnKill(
            RelicDefinition relic,
            ConditionTemplate condition)
        {
            var template = ScriptableObject.CreateInstance<RegisterConditionOnKillEffectTemplate>();
            template.name = $"{relic.name} On Kill";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("conditionTemplate").objectReferenceValue = condition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static EnableDashContactDamageEffectTemplate Dash(RelicDefinition relic, float damage)
        {
            var template = ScriptableObject.CreateInstance<EnableDashContactDamageEffectTemplate>();
            template.name = $"{relic.name} Dash Contact";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("damage").floatValue = damage;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static EnableManaBarrierEffectTemplate Barrier(
            RelicDefinition relic,
            ConditionTemplate condition)
        {
            var template = ScriptableObject.CreateInstance<EnableManaBarrierEffectTemplate>();
            template.name = $"{relic.name} Barrier";
            var serialized = new SerializedObject(template);
            serialized.FindProperty("conditionTemplate").objectReferenceValue = condition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return template;
        }

        private static void ClearLegacy(SerializedObject serialized, string propertyName)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                return;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue = null;
                    break;
                case SerializedPropertyType.Float:
                    property.floatValue = 0f;
                    break;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                    property.intValue = 0;
                    break;
            }
        }
    }
}
