using System.Text;
using PrimeTween;
using UnityEngine;

// Self-contained probe: PrimeTween LightIntensity + idle/selected snap (EditMode-safe).
public static class ProbeLightIntensityTween
{
    const float Idle = 0f;
    const float Selected = 1.3f;

    public static string Main()
    {
        var report = new StringBuilder();
        var go = new GameObject("LightProbe");
        try
        {
            var light = go.AddComponent<Light>();
            light.enabled = true;
            light.intensity = Selected;

            // Idle snap (mirrors CrossroadsDestinationInteractable EditMode path).
            light.intensity = Idle;
            report.Append("idleEnabled=").Append(light.enabled);
            report.Append(" idleIntensity=").Append(light.intensity);
            if (!light.enabled || Mathf.Abs(light.intensity - Idle) > 0.001f)
            {
                return "FAIL idle snap " + report;
            }

            // Selected snap.
            light.intensity = Selected;
            report.Append(" selectedIntensity=").Append(light.intensity);
            if (!light.enabled || Mathf.Abs(light.intensity - Selected) > 0.001f)
            {
                return "FAIL selected snap " + report;
            }

            // Start a tween and complete it (same API production uses).
            light.intensity = Idle;
            var tween = Tween.LightIntensity(light, Selected, new TweenSettings(0.28f, Ease.OutCubic));
            report.Append(" tweenAlive=").Append(tween.isAlive);
            if (tween.isAlive)
            {
                tween.Complete();
            }

            report.Append(" afterComplete=").Append(light.intensity);
            if (!light.enabled || Mathf.Abs(light.intensity - Selected) > 0.001f)
            {
                return "FAIL LightIntensity Complete " + report;
            }

            Tween.StopAll(light);
            light.intensity = Selected;
            var outTween = Tween.LightIntensity(light, Idle, new TweenSettings(0.28f, Ease.OutCubic));
            if (outTween.isAlive)
            {
                outTween.Complete();
            }

            report.Append(" afterOut=").Append(light.intensity);
            if (!light.enabled || Mathf.Abs(light.intensity - Idle) > 0.001f)
            {
                return "FAIL LightIntensity out Complete " + report;
            }

            report.Append(" OK");
            return report.ToString();
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
