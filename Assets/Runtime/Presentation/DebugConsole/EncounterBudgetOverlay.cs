using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Development readout for the encounter budget. Follows the room the player is in,
    /// lists what the open wave bought, and marks the spawn points that wave chose.
    /// </summary>
    public sealed class EncounterBudgetOverlay : MonoBehaviour
    {
        private const float MarkerEpsilon = 0.2f;

        public static bool Visible { get; set; } = false;

        private readonly List<IEncounterBudgetDebugSource> sources = new List<IEncounterBudgetDebugSource>();
        private readonly EncounterBudgetDebugSnapshot snapshot = new EncounterBudgetDebugSnapshot();
        private IEncounterBudgetDebugSource follow;
        private float nextSearch;
        private Texture2D pixel;
        private GUIStyle label;
        private GUIStyle chip;
        private readonly BarFillMotion budgetFill = new BarFillMotion();
        private readonly BarFillMotion intensityFill = new BarFillMotion();
        private readonly BarFillMotion tensionFill = new BarFillMotion();
        private readonly BarFillMotion fatigueFill = new BarFillMotion();

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                Destroy(this);
                return;
            }

            this.pixel = new Texture2D(1, 1);
            this.pixel.SetPixel(0, 0, Color.white);
            this.pixel.Apply();
        }

        private void OnDestroy()
        {
            this.budgetFill.Stop();
            this.intensityFill.Stop();
            this.tensionFill.Stop();
            this.fatigueFill.Stop();
            if (this.pixel != null)
            {
                Destroy(this.pixel);
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                Visible = !Visible;
            }

            var missing = this.follow is Object source && source == null;
            if (missing || this.follow == null || Time.unscaledTime >= this.nextSearch)
            {
                this.nextSearch = Time.unscaledTime + 0.2f;
                this.RefreshFollow();
            }
        }

        private void OnGUI()
        {
            if (!Visible)
            {
                return;
            }

            this.EnsureStyles();
            var wallet = EncounterBudgetHost.Shared;
            var current = wallet != null ? wallet.Current : 0;
            var ceiling = wallet != null ? wallet.Ceiling : 0;
            if (this.follow != null)
            {
                this.follow.CopyBudgetDebug(this.snapshot);
                if (wallet == null)
                {
                    current = this.snapshot.WalletCurrent;
                    ceiling = this.snapshot.WalletCeiling;
                }
            }

            var top = this.DrawBar(12f, current, ceiling);
            top = this.DrawIntensityBar(top);
            top = this.DrawTensionBar(top);
            top = this.DrawFatigueBar(top);
            top = this.DrawPanel(top, RunPacingDebug.FormatReadings(RunPacingDebug.Portrait));
            if (this.follow == null)
            {
                this.DrawPanel(top, "no encounter");
                return;
            }

            this.DrawPanel(top, EncounterBudgetDebug.Format(this.snapshot));
            this.DrawMarkers();
        }

        private void RefreshFollow()
        {
            this.sources.Clear();
            var waves = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < waves.Length; i++)
            {
                this.sources.Add(waves[i]);
            }

            var elites = Object.FindObjectsByType<EliteEncounterDirector>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < elites.Length; i++)
            {
                this.sources.Add(elites[i]);
            }

            DebugConsolePlayerResolver.TryResolveActiveRoomId(out var roomId);
            this.follow = EncounterBudgetDebug.Choose(roomId, this.sources);
        }

        private float DrawBar(float top, int current, int ceiling)
        {
            var span = ceiling > 0 ? ceiling : 1;
            var fill = Mathf.Clamp01(current / (float)span);
            this.budgetFill.SetTarget(fill);
            var caption = ceiling > 0 ? $"{current}/{ceiling}" : "0/0";
            return this.DrawFillBar(top, this.budgetFill.Shown, new Color(0.45f, 0.95f, 1f, 0.95f), caption);
        }

        private float DrawIntensityBar(float top)
        {
            var intensity = Mathf.Clamp01(RunPacingDebug.Intensity);
            this.intensityFill.SetTarget(intensity);
            return this.DrawFillBar(
                top,
                this.intensityFill.Shown,
                new Color(1f, 0.72f, 0.2f, 0.95f),
                RunPacingDebug.Format(intensity));
        }

        private float DrawTensionBar(float top)
        {
            var tension = Mathf.Clamp01(RunPacingDebug.Tension);
            this.tensionFill.SetTarget(tension);
            return this.DrawFillBar(
                top,
                this.tensionFill.Shown,
                new Color(0.95f, 0.38f, 0.34f, 0.95f),
                RunPacingDebug.FormatTension(tension));
        }

        private float DrawFatigueBar(float top)
        {
            var fatigue = Mathf.Clamp01(RunPacingDebug.Fatigue);
            this.fatigueFill.SetTarget(fatigue);
            return this.DrawFillBar(
                top,
                this.fatigueFill.Shown,
                new Color(0.72f, 0.55f, 1f, 0.95f),
                RunPacingDebug.FormatFatigue(fatigue));
        }

        private float DrawFillBar(float top, float fill, Color color, string caption)
        {
            const float Width = 420f;
            const float Height = 18f;
            var rect = new Rect(12f, top, Width, Height);
            this.DrawPlate(rect, 0.78f);
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, Width * Mathf.Clamp01(fill), Height), this.pixel);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 6f, rect.y - 1f, Width - 12f, Height), caption, this.chip);
            return rect.yMax + 8f;
        }

        private float DrawPanel(float top, string text)
        {
            var content = new GUIContent(text);
            var width = this.label.CalcSize(content).x;
            var height = this.label.CalcHeight(content, width);
            var rect = new Rect(12f, top, width + 20f, height + 16f);
            this.DrawPlate(rect, 0.78f);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, width, height), content, this.label);
            return rect.yMax + 8f;
        }

        private void DrawPlate(Rect rect, float alpha)
        {
            var previous = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, alpha);
            GUI.DrawTexture(rect, this.pixel);
            GUI.color = previous;
        }

        private void DrawMarkers()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            for (var i = 0; i < this.snapshot.Candidates.Count; i++)
            {
                if (this.IsChosen(this.snapshot.Candidates[i]))
                {
                    continue;
                }

                this.DrawMarker(camera, this.snapshot.Candidates[i], new Color(1f, 1f, 1f, 0.45f), null);
            }

            for (var i = 0; i < this.snapshot.Chosen.Count; i++)
            {
                var elite = i < this.snapshot.Picks.Count && this.snapshot.Picks[i].Elite;
                var color = elite ? new Color(1f, 0.82f, 0.25f) : new Color(0.45f, 0.95f, 1f);
                var name = i < this.snapshot.Picks.Count ? this.snapshot.Picks[i].Name : null;
                this.DrawMarker(camera, this.snapshot.Chosen[i], color, name);
            }
        }

        private bool IsChosen(Vector3 point)
        {
            for (var i = 0; i < this.snapshot.Chosen.Count; i++)
            {
                if (Vector3.Distance(this.snapshot.Chosen[i], point) <= MarkerEpsilon)
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawMarker(Camera camera, Vector3 world, Color color, string caption)
        {
            var view = camera.WorldToViewportPoint(world);
            if (view.z <= 0f)
            {
                return;
            }

            var x = view.x * Screen.width;
            var y = (1f - view.y) * Screen.height;
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x - 5f, y - 5f, 10f, 10f), this.pixel);
            GUI.color = previous;
            if (!string.IsNullOrEmpty(caption))
            {
                var content = new GUIContent(caption);
                var size = this.chip.CalcSize(content);
                GUI.Label(new Rect(x + 8f, y - size.y - 2f, size.x, size.y), content, this.chip);
            }
        }

        private void EnsureStyles()
        {
            if (this.label != null)
            {
                return;
            }

            this.label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                wordWrap = false,
                richText = false,
                alignment = TextAnchor.UpperLeft,
            };
            this.label.normal.textColor = Color.white;
            this.chip = new GUIStyle(this.label)
            {
                fontSize = 14,
            };
        }
    }
}
