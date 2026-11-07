using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.OnScreenControls;
using UnityEngine;

public static class PlayModeSmokeFirstArena
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        await Task.Delay(500);

        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var health = Object.FindFirstObjectByType<HealthBehaviour>();
        var experience = Object.FindFirstObjectByType<ExperienceBehaviour>();
        var ability = Object.FindFirstObjectByType<SignatureAbilityBehaviour>();
        var healthBar = Object.FindFirstObjectByType<HealthBar>();
        var xpBar = Object.FindFirstObjectByType<ExperienceBar>();
        var cooldown = Object.FindFirstObjectByType<AbilityCooldownIndicator>();
        var onScreen = Object.FindFirstObjectByType<OnScreenControlsVisualizer>();

        sb.AppendLine($"player={(player != null)} pos={(player != null ? player.transform.position.ToString("F2") : "n/a")}");
        sb.AppendLine($"health={(health != null)} xp={(experience != null)} ability={(ability != null)}");
        sb.AppendLine($"healthBar={(healthBar != null)} xpBar={(xpBar != null)} cooldownHud={(cooldown != null)} onScreen={(onScreen != null)}");

        if (ability?.Ability != null)
        {
            sb.AppendLine($"abilityReadyBefore={ability.Ability.IsReady}");
            var cast = ability.Ability.TryCast();
            sb.AppendLine($"castOk={cast} readyAfter={ability.Ability.IsReady} remaining={ability.Ability.Remaining:F2}");
        }

        if (experience?.Experience != null)
        {
            sb.AppendLine($"level={experience.Experience.Level} xp={experience.Experience.Current.Value}/{experience.Experience.Required.Value}");
            experience.Experience.Gain(null, 25f);
            sb.AppendLine($"afterGrant level={experience.Experience.Level} xp={experience.Experience.Current.Value}");
        }

        if (health?.Health != null)
        {
            sb.AppendLine($"hp={health.Health.Current.Value}/{health.Health.Maximum.Value}");
            health.Health.TakeDamage(null, 20f, null);
            sb.AppendLine($"hpAfterDamage={health.Health.Current.Value}");
        }

        // Let a couple frames tick for HUD/ability cooldown.
        await Task.Delay(200);
        if (ability?.Ability != null)
        {
            sb.AppendLine($"abilityReadyPct={ability.Ability.GetReadyPercentage():F2}");
        }

        return sb.ToString();
    }
}
