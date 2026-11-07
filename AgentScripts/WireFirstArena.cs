using System;
using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WireFirstArena
{
    private const string ScenePath = "Assets/Scenes/FirstArena.unity";
    private const string UiRootPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string HudPath = "Assets/Runtime/UI/HUD/HUD.prefab";
    private const string ExperienceBarPrefabPath = "Assets/Runtime/UI/HUD/ExperienceBar/ExperienceBar.prefab";

    public static string Run()
    {
        EnsureExperienceLevelLabel();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var player = GameObject.Find("PlayerCharacter");
        if (player == null)
        {
            throw new InvalidOperationException("PlayerCharacter missing from FirstArena.");
        }

        var mainCanvas = GameObject.Find("MainCanvas");
        if (mainCanvas != null)
        {
            UnityEngine.Object.DestroyImmediate(mainCanvas);
        }

        var existingUiRoot = GameObject.Find("UIRoot");
        if (existingUiRoot != null)
        {
            UnityEngine.Object.DestroyImmediate(existingUiRoot);
        }

        var uiRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPath);
        GameObject uiRoot;
        if (uiRootPrefab != null)
        {
            uiRoot = (GameObject)PrefabUtility.InstantiatePrefab(uiRootPrefab, scene);
            uiRoot.name = "UIRoot";
        }
        else
        {
            uiRoot = new GameObject("UIRoot", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(uiRoot, scene);
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            PrefabUtility.InstantiatePrefab(hudPrefab, uiRoot.transform);
        }

        WireHudEntities(player);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            for (var i = 1; i < scenes.Count; i++)
            {
                if (scenes[i].path.Contains("SampleScene"))
                {
                    var sample = scenes[i];
                    sample.enabled = false;
                    scenes[i] = sample;
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
        else
        {
            var scenes = EditorBuildSettings.scenes.ToArray();
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i].enabled = true;
                }
                else if (scenes[i].path.Contains("SampleScene"))
                {
                    scenes[i].enabled = false;
                }
            }

            EditorBuildSettings.scenes = scenes;
        }

        AssetDatabase.SaveAssets();
        return $"Wired FirstArena HUD to {player.name}; build settings updated.";
    }

    private static void WireHudEntities(GameObject player)
    {
        var health = player.GetComponent<HealthBehaviour>();
        var mana = player.GetComponent<ManaBehaviour>();
        var experience = player.GetComponent<ExperienceBehaviour>();
        var ability = player.GetComponent<SignatureAbilityBehaviour>();

        foreach (var healthBar in UnityEngine.Object.FindObjectsByType<HealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(healthBar);
            so.FindProperty("entity").objectReferenceValue = health;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(healthBar);
        }

        foreach (var manaBar in UnityEngine.Object.FindObjectsByType<ManaBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(manaBar);
            so.FindProperty("entity").objectReferenceValue = mana;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manaBar);
        }

        foreach (var xpBar in UnityEngine.Object.FindObjectsByType<ExperienceBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(xpBar);
            so.FindProperty("entity").objectReferenceValue = experience;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(xpBar);
        }

        foreach (var cooldown in UnityEngine.Object.FindObjectsByType<AbilityCooldownIndicator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(cooldown);
            so.FindProperty("entity").objectReferenceValue = ability;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cooldown);
        }
    }

    private static void EnsureExperienceLevelLabel()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExperienceBarPrefabPath);
        if (prefab == null)
        {
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(ExperienceBarPrefabPath);
        try
        {
            var view = root.GetComponent<ExperienceBarView>();
            if (view == null)
            {
                return;
            }

            var so = new SerializedObject(view);
            var levelProp = so.FindProperty("levelLabel");
            if (levelProp.objectReferenceValue != null)
            {
                return;
            }

            var labelGo = new GameObject("LevelLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(root.transform, false);
            var rect = labelGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(-48f, 0f);
            rect.sizeDelta = new Vector2(56f, 28f);

            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "Lv 1";
            tmp.fontSize = 18f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            levelProp.objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ExperienceBarPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
