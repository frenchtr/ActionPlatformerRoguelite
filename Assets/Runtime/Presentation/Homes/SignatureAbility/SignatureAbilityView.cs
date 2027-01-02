using System;
using System.Collections.Generic;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.CardTooltips;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility
{
    public sealed class SignatureAbilityView : MonoBehaviour, ISignatureAbilityView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private TextMeshProUGUI statusLabel;

        [SerializeField]
        private Button closeButton;

        [SerializeField]
        private SignatureAbilityRowView rowPrefab;

        [SerializeField]
        private Transform rowsParent;

        private readonly List<SignatureAbilityRowView> rows = new();
        private readonly List<string> rowIds = new();
        private readonly List<Button> equipButtons = new();
        private SignatureAbilityRowPresentation[] shown = Array.Empty<SignatureAbilityRowPresentation>();
        private CardTooltipPanel tooltipPanel;
        private CardSelectionTooltips selectionTooltips;

        public event Action<string> EquipClicked;

        public event Action CloseClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        private void OnEnable()
        {
            if (this.closeButton != null)
            {
                this.closeButton.onClick.AddListener(this.OnCloseClicked);
            }
        }

        private void OnDisable()
        {
            if (this.closeButton != null)
            {
                this.closeButton.onClick.RemoveListener(this.OnCloseClicked);
            }
        }

        private void OnDestroy()
        {
            this.ClearRows();
        }

        public void Show()
        {
            if (this.root != null)
            {
                this.root.SetActive(true);
            }
        }

        public void Hide()
        {
            this.tooltipPanel?.Hide();
            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        public bool TryCloseTooltip()
        {
            return this.selectionTooltips != null && this.selectionTooltips.TryHandleCancel();
        }

        public void SetStatus(string status)
        {
            if (this.statusLabel != null)
            {
                this.statusLabel.text = status ?? string.Empty;
            }
        }

        public void SetRows(IReadOnlyList<SignatureAbilityRowPresentation> presentations)
        {
            var count = presentations?.Count ?? 0;
            this.shown = new SignatureAbilityRowPresentation[count];
            for (var i = 0; i < count; i++)
            {
                this.shown[i] = presentations[i];
            }

            this.EnsureTooltips();
            this.EnsureRowCount(count);
            this.rowIds.Clear();
            this.equipButtons.Clear();

            var preferredIndex = PreferredRowIndex(presentations);
            Button equippedButton = null;
            for (var i = 0; i < this.rows.Count; i++)
            {
                var row = this.rows[i];
                if (row == null)
                {
                    continue;
                }

                if (i >= count)
                {
                    row.gameObject.SetActive(false);
                    this.rowIds.Add(null);
                    continue;
                }

                var presentation = presentations[i];
                this.rowIds.Add(presentation.Id);
                row.Bind(presentation);

                var equip = row.EquipButton;
                if (equip != null && equip.interactable && equip.gameObject.activeInHierarchy)
                {
                    this.equipButtons.Add(equip);
                    if (i == preferredIndex)
                    {
                        equippedButton = equip;
                    }
                }
            }

            MenuListNavigation.WireVertical(this.equipButtons, this.closeButton);
            Canvas.ForceUpdateCanvases();
            MenuListNavigation.Focus(equippedButton, this.equipButtons, this.closeButton);
        }

        internal static int PreferredRowIndex(IReadOnlyList<SignatureAbilityRowPresentation> presentations)
        {
            if (presentations == null || presentations.Count == 0)
            {
                return -1;
            }

            var equipped = MenuListNavigation.FirstIndex(presentations, row => row.IsEquipped);
            return equipped >= 0 ? equipped : 0;
        }

        private void EnsureRowCount(int count)
        {
            if (this.rowPrefab == null || this.rowsParent == null)
            {
                return;
            }

            while (this.rows.Count < count)
            {
                var instance = Instantiate(this.rowPrefab, this.rowsParent);
                instance.name = $"Row{this.rows.Count}";
                var index = this.rows.Count;
                instance.EquipClicked += () => this.OnEquipClicked(index);
                this.rows.Add(instance);
            }
        }

        private void ClearRows()
        {
            for (var i = 0; i < this.rows.Count; i++)
            {
                var row = this.rows[i];
                if (row == null)
                {
                    continue;
                }

                Destroy(row.gameObject);
            }

            this.rows.Clear();
            this.rowIds.Clear();
            this.equipButtons.Clear();
        }

        private void OnEquipClicked(int index)
        {
            if (index < 0 || index >= this.rowIds.Count)
            {
                return;
            }

            var id = this.rowIds[index];
            if (!string.IsNullOrEmpty(id))
            {
                this.EquipClicked?.Invoke(id);
            }
        }

        private void OnCloseClicked()
        {
            this.CloseClicked?.Invoke();
        }

        private void LateUpdate()
        {
            this.selectionTooltips?.Refresh();
        }

        private void EnsureTooltips()
        {
            var parent = this.root != null ? this.root.transform : this.transform;
            this.tooltipPanel = CardTooltipPanel.Ensure(parent);
            this.selectionTooltips = this.GetComponent<CardSelectionTooltips>()
                ?? this.gameObject.AddComponent<CardSelectionTooltips>();
            this.selectionTooltips.Bind(
                this.tooltipPanel,
                this.FindFocusedRowIndex,
                this.DescribeTooltip);
        }

        private int FindFocusedRowIndex()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (selected == null)
            {
                return -1;
            }

            for (var i = 0; i < this.equipButtons.Count; i++)
            {
                if (this.equipButtons[i] != null && selected == this.equipButtons[i].gameObject)
                {
                    return i;
                }
            }

            return -1;
        }

        private string DescribeTooltip(int index)
        {
            if (index < 0 || index >= this.shown.Length)
            {
                return string.Empty;
            }

            var presentation = this.shown[index];
            return string.IsNullOrEmpty(presentation.Tooltip)
                ? presentation.Title + "\n" + presentation.Description
                : presentation.Tooltip;
        }
    }
}
