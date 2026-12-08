using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    /// <summary>
    /// Development readout for the encounter budget. Follows the room the player is in,
    /// lists what the open wave bought, and marks the spawn points that wave chose.
    /// </summary>
    public sealed class EncounterBudgetOverlay : MonoBehaviour
    {
        private const float MarkerEpsilon = 0.2f;

        public static bool Visible { get; set; } = true;

        private readonly List<IEncounterBudgetDebugSource> sources = new List<IEncounterBudgetDebugSource>();
        private readonly EncounterBudgetDebugSnapshot snapshot = new EncounterBudgetDebugSnapshot();
        private IEncounterBudgetDebugSource follow;
        private float nextSearch;
        private Texture2D pixel;
        private GUIStyle label;
        private GUIStyle chip;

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
            if (this.follow == null)
            {
                return;
            }

            this.follow.CopyBudgetDebug(this.snapshot);
            this.EnsureStyles();
            if (!Visible)
            {
                this.DrawChip();
                return;
            }

            this.DrawPanel(EncounterBudgetDebug.Format(this.snapshot));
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

        private void DrawChip()
        {
            const string Caption = "F3 budget";
            var size = this.chip.CalcSize(new GUIContent(Caption));
            var rect = new Rect(12f, 12f, size.x + 16f, size.y + 8f);
            this.DrawPlate(rect, 0.55f);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, size.x, size.y), Caption, this.chip);
        }

        private void DrawPanel(string text)
        {
            var content = new GUIContent(text);
            var width = this.label.CalcSize(content).x;
            var height = this.label.CalcHeight(content, width);
            var rect = new Rect(12f, 12f, width + 20f, height + 16f);
            this.DrawPlate(rect, 0.78f);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, width, height), content, this.label);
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
                var guarantee = i < this.snapshot.Picks.Count && this.snapshot.Picks[i].Guarantee;
                var color = guarantee ? new Color(1f, 0.82f, 0.25f) : new Color(0.45f, 0.95f, 1f);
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
