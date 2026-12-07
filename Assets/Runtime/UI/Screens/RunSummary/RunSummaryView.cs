using System;
using System.Collections.Generic;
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
        private Button continueEndlessButton;

        public event Action ReturnToHubClicked;

        public event Action ContinueEndlessClicked;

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

        public void Show(RunSummaryPresentation presentation)
        {
            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
            }

            if (this.detailsText != null)
            {
                this.detailsText.text = presentation.DetailsText ?? string.Empty;
            }

            this.RebuildChoiceRows(presentation.Build);
            this.EnsureContinueButton();
            this.SetEndlessChoiceVisible(presentation.OfferEndlessContinue);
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
            this.SetEndlessChoiceVisible(false);
        }

        private void EnsureContinueButton()
        {
            if (this.continueEndlessButton != null || this.returnToHubButton == null)
            {
                return;
            }

            var clone = UnityEngine.Object.Instantiate(
                this.returnToHubButton.gameObject,
                this.returnToHubButton.transform.parent);
            clone.name = "Continue";
            clone.transform.SetSiblingIndex(this.returnToHubButton.transform.GetSiblingIndex());
            var label = clone.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = "Continue";
            }

            this.continueEndlessButton = clone.GetComponent<Button>();
            if (this.continueEndlessButton != null)
            {
                this.continueEndlessButton.onClick.RemoveAllListeners();
                this.continueEndlessButton.onClick.AddListener(this.OnContinueClicked);
            }

            clone.SetActive(false);
        }

        private void SetEndlessChoiceVisible(bool visible)
        {
            if (this.continueEndlessButton != null)
            {
                this.continueEndlessButton.gameObject.SetActive(visible);
            }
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

        private void OnContinueClicked()
        {
            this.ContinueEndlessClicked?.Invoke();
        }
    }
}
