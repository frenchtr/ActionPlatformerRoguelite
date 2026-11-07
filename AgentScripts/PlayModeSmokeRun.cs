using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.OnScreenControls;
using UnityEngine;

public static class PlayModeSmokeRun
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        await Task.Delay(500);

        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var spawn = Object.FindFirstObjectByType<PlayerSpawnPoint>();
        var level = GameObject.Find("FirstArenaLevel");
        var health = Object.FindFirstObjectByType<HealthBehaviour>();
        var experience = Object.FindFirstObjectByType<ExperienceBehaviour>();
        var ability = Object.FindFirstObjectByType<SignatureAbilityBehaviour>();
        var healthBar = Object.FindFirstObjectByType<HealthBar>();
        var xpBar = Object.FindFirstObjectByType<ExperienceBar>();
        var cooldown = Object.FindFirstObjectByType<AbilityCooldownIndicator>();
        var onScreen = Object.FindFirstObjectByType<OnScreenControlsVisualizer>();

        sb.AppendLine($"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        sb.AppendLine($"levelPrefab={(level != null)} spawn={(spawn != null)} player={(player != null)} pos={(player != null ? player.transform.position.ToString("F2") : "n/a")}");
        sb.AppendLine($"healthBar={(healthBar != null)} xpBar={(xpBar != null)} cooldownHud={(cooldown != null)} onScreen={(onScreen != null)}");

        if (ability?.Ability != null)
        {
            var cast = ability.Ability.TryCast();
            sb.AppendLine($"castOk={cast} readyAfter={ability.Ability.IsReady} remaining={ability.Ability.Remaining:F2}");
        }

        if (experience?.Experience != null)
        {
            experience.Experience.Gain(null, 25f);
            sb.AppendLine($"xpAfterGrant={experience.Experience.Current.Value} level={experience.Experience.Level}");
        }

        if (health?.Health != null)
        {
            health.Health.TakeDamage(null, 20f, null);
            sb.AppendLine($"hpAfterDamage={health.Health.Current.Value}");
        }

        await Task.Delay(200);
        return sb.ToString();
    }
}
