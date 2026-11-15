using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

public static class PlayModeSmokeBoss
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        await Task.Delay(800);

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var arena = GameObject.Find("BossArenaLevel");
        var boss = Object.FindFirstObjectByType<BossController>();
        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var clear = Object.FindFirstObjectByType<BossClearFlowBehaviour>();
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();

        sb.AppendLine($"scene={scene}");
        sb.AppendLine($"arena={(arena != null)} boss={(boss != null)} player={(player != null)} clear={(clear != null)} tracker={(tracker != null)}");

        if (boss == null || tracker?.Tracker == null)
        {
            return sb.ToString();
        }

        var sawBusy = false;
        var sawSlash = false;
        var sawSlam = false;
        var sawCharge = false;
        var deadline = Time.realtimeSinceStartup + 14f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (boss.Phase != BossAttackPhase.Idle)
            {
                sawBusy = true;
                switch (boss.CurrentAttack)
                {
                    case BossAttackKind.Slash:
                        sawSlash = true;
                        break;
                    case BossAttackKind.Slam:
                        sawSlam = true;
                        break;
                    case BossAttackKind.Charge:
                        sawCharge = true;
                        break;
                }
            }

            if (sawSlash && sawSlam && sawCharge)
            {
                break;
            }

            await Task.Delay(100);
        }

        sb.AppendLine($"patterns busy={sawBusy} slash={sawSlash} slam={sawSlam} charge={sawCharge}");

        var bossHealth = boss.GetComponent<HealthBehaviour>();
        if (bossHealth?.Health != null)
        {
            var hp = bossHealth.Health.Current.Value;
            bossHealth.Health.TakeDamage(null, hp + 1f, null);
            // Killable reacts to DamagedSignal; wait a frame for death.
            await Task.Delay(200);
            sb.AppendLine($"bossKilled={(boss == null || boss.GetComponent<KillableBehaviour>()?.IsKilled == true)}");
        }

        await Task.Delay(200);
        sb.AppendLine($"pendingVictory={tracker.Tracker.PendingBossVictory} waitingOffering={(clear?.Flow != null && clear.Flow.IsWaitingForOffering)} hasEndedBeforeOffer={tracker.Tracker.HasEnded}");

        var busAsset = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
            "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset");
        ISignalBus bus = busAsset;
        bus?.Publish(new OfferingTakenSignal { DisplayName = "Boss Smoke Reward" });

        await Task.Delay(250);
        sb.AppendLine($"hasEndedAfterOffer={tracker.Tracker.HasEnded}");

        return sb.ToString();
    }
}
