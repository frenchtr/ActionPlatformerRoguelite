using System;
using System.Text;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary
{
    public sealed class RunSummaryView : MonoBehaviour, IRunSummaryView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private TextMeshProUGUI titleText;
        [SerializeField]
        private TextMeshProUGUI detailsText;
        [SerializeField]
        private Button returnToHubButton;

        public event Action ReturnToHubClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }

            this.Hide();
        }

        private void OnEnable()
        {
            if (this.returnToHubButton != null)
            {
                this.returnToHubButton.onClick.AddListener(this.OnReturnClicked);
            }
        }

        private void OnDisable()
        {
            if (this.returnToHubButton != null)
            {
                this.returnToHubButton.onClick.RemoveListener(this.OnReturnClicked);
            }
        }

        public void Show(RunSummaryData summary)
        {
            if (this.titleText != null)
            {
                this.titleText.text = summary.Outcome == RunOutcome.Victory ? "Victory" : "Defeat";
            }

            if (this.detailsText != null)
            {
                var builder = new StringBuilder();
                builder.AppendLine($"Time: {FormatDuration(summary.DurationSeconds)}");
                builder.AppendLine($"Level: {summary.Level}");
                builder.AppendLine($"Kills: {summary.Kills}");
                builder.AppendLine($"Currency: +{summary.CurrencyEarned}");
                builder.AppendLine();
                builder.AppendLine("Build:");
                if (summary.Build == null || summary.Build.Count == 0)
                {
                    builder.AppendLine("  (none)");
                }
                else
                {
                    for (var i = 0; i < summary.Build.Count; i++)
                    {
                        builder.AppendLine($"  - {summary.Build[i]}");
                    }
                }

                this.detailsText.text = builder.ToString();
            }

            this.root.SetActive(true);
        }

        public void Hide()
        {
            this.root.SetActive(false);
        }

        private void OnReturnClicked()
        {
            this.ReturnToHubClicked?.Invoke();
        }

        private static string FormatDuration(float seconds)
        {
            var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            var minutes = total / 60;
            var secs = total % 60;
            return $"{minutes:00}:{secs:00}";
        }
    }
}
