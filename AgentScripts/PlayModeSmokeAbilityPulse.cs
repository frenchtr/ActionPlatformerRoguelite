using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using UnityEditor;
using UnityEngine;

public static class PlayModeSmokeAbilityPulse
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        await Task.Delay(500);

        var ability = Object.FindFirstObjectByType<SignatureAbilityBehaviour>();
        var cooldownHud = Object.FindFirstObjectByType<AbilityCooldownIndicator>();
        sb.AppendLine($"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        sb.AppendLine($"ability={(ability != null)} cooldownHud={(cooldownHud != null)}");

        if (ability == null)
        {
            return sb.ToString();
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/TargetDummy/TargetDummy.prefab");
        if (prefab == null)
        {
            sb.AppendLine("dummyPrefab=missing");
            return sb.ToString();
        }

        var dummyGo = Object.Instantiate(prefab);
        dummyGo.name = "AbilityPulseSmokeDummy";
        dummyGo.transform.position = ability.transform.position + Vector3.right * 0.75f;
        Physics.SyncTransforms();
        await Task.Yield();
        Physics.SyncTransforms();

        var targetHealth = dummyGo.GetComponent<IHasHealth>();
        float hpBefore = targetHealth?.Health?.Current?.Value ?? -1f;

        bool cast1 = ability.TryCast();
        float hpAfter = targetHealth?.Health?.Current?.Value ?? -1f;
        bool cast2 = ability.TryCast();

        sb.AppendLine($"cast1={cast1} cast2WhileCooling={cast2}");
        sb.AppendLine($"cooling={!ability.Ability.IsReady} remaining={ability.Ability.Remaining:F2} readyPct={ability.Ability.GetReadyPercentage():F2}");
        sb.AppendLine($"hpBefore={hpBefore:F1} hpAfter={hpAfter:F1} damaged={(hpAfter < hpBefore)}");

        Object.Destroy(dummyGo);
        await Task.Delay(100);
        return sb.ToString();
    }
}
