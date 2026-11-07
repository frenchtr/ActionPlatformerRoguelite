using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VerifyAndFinishFirstArena
{
    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/FirstArena.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();

        var uiRoot = Object.FindFirstObjectByType<UIRoot>();
        if (uiRoot != null)
        {
            var so = new SerializedObject(uiRoot);
            var push = so.FindProperty("pushOfferingOnStart");
            if (push != null && push.boolValue)
            {
                push.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiRoot);
                sb.AppendLine("Disabled pushOfferingOnStart on FirstArena UIRoot instance.");
            }
        }

        void Check(string name, Object entity)
        {
            sb.AppendLine($"{name} entity={(entity != null ? entity.name : "NULL")}");
        }

        foreach (var bar in Object.FindObjectsByType<HealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            Check("HealthBar", so.FindProperty("entity").objectReferenceValue);
        }

        foreach (var bar in Object.FindObjectsByType<ManaBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            Check("ManaBar", so.FindProperty("entity").objectReferenceValue);
        }

        foreach (var bar in Object.FindObjectsByType<ExperienceBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            Check("ExperienceBar", so.FindProperty("entity").objectReferenceValue);
            var view = bar.GetComponent<ExperienceBarView>();
            var viewSo = new SerializedObject(view);
            Check("ExperienceBar.levelLabel", viewSo.FindProperty("levelLabel").objectReferenceValue);
        }

        foreach (var bar in Object.FindObjectsByType<AbilityCooldownIndicator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            Check("AbilityCooldown", so.FindProperty("entity").objectReferenceValue);
        }

        var player = GameObject.Find("PlayerCharacter");
        sb.AppendLine($"Player has SignatureAbility={player?.GetComponent<SignatureAbilityBehaviour>() != null}");
        sb.AppendLine($"Player has Experience={player?.GetComponent<ExperienceBehaviour>() != null}");
        sb.AppendLine($"Player has Health={player?.GetComponent<HealthBehaviour>() != null}");
        sb.AppendLine($"Player has Mana={player?.GetComponent<ManaBehaviour>() != null}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        sb.AppendLine("Build scenes:");
        foreach (var s in EditorBuildSettings.scenes)
        {
            sb.AppendLine($"  {(s.enabled ? "[x]" : "[ ]")} {s.path}");
        }

        return sb.ToString();
    }
}
