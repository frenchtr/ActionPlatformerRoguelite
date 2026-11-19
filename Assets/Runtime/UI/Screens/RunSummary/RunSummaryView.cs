using System;
using System.Collections.Generic;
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
        private RectTransform choiceContent;
        [SerializeField]
        private GameObject choiceRowPrefab;
        [SerializeField]
        private Button returnToHubButton;

        private readonly List<GameObject> spawnedRows = new();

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
                this.detailsText.text = builder.ToString().TrimEnd();
            }

            this.RebuildChoiceRows(summary.Build);
            this.root.SetActive(true);
        }

        public void Hide()
        {
            this.ClearChoiceRows();
            if (this.root != null)
            {
                this.root.SetActive(false);
            }

            this.SetReturnInteractable(true);
        }

        public void SetReturnInteractable(bool interactable)
        {
            if (this.returnToHubButton != null)
            {
                this.returnToHubButton.interactable = interactable;
            }
        }

        private void RebuildChoiceRows(IReadOnlyList<RunChoiceSummary> build)
        {
            this.ClearChoiceRows();

            if (this.choiceContent == null || this.choiceRowPrefab == null)
            {
                return;
            }

            if (build == null || build.Count == 0)
            {
                this.SpawnRow(bindEmpty: true, choice: default);
                return;
            }

            for (var i = 0; i < build.Count; i++)
            {
                this.SpawnRow(bindEmpty: false, choice: build[i]);
            }
        }

        private void SpawnRow(bool bindEmpty, RunChoiceSummary choice)
        {
            var rowObject = UnityEngine.Object.Instantiate(this.choiceRowPrefab, this.choiceContent);
            rowObject.SetActive(true);
            this.spawnedRows.Add(rowObject);

            var binder = rowObject.GetComponent<RunChoiceRowBinder>();
            if (binder == null)
            {
                return;
            }

            if (bindEmpty)
            {
                binder.BindEmpty();
            }
            else
            {
                binder.Bind(choice);
            }
        }

        private void ClearChoiceRows()
        {
            for (var i = 0; i < this.spawnedRows.Count; i++)
            {
                if (this.spawnedRows[i] != null)
                {
                    UnityEngine.Object.Destroy(this.spawnedRows[i]);
                }
            }

            this.spawnedRows.Clear();

            if (this.choiceContent == null)
            {
                return;
            }

            for (var i = this.choiceContent.childCount - 1; i >= 0; i--)
            {
                var child = this.choiceContent.GetChild(i);
                if (child != null)
                {
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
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
