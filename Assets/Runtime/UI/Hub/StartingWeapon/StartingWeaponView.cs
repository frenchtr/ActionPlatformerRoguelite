using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.StartingWeapon
{
    public sealed class StartingWeaponView : MonoBehaviour, IStartingWeaponView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private Button closeButton;
        [SerializeField]
        private StartingWeaponRowView rowPrefab;
        [SerializeField]
        private Transform rowsParent;

        private readonly List<StartingWeaponRowView> rows = new();
        private readonly List<string> rowIds = new();
        private readonly List<Button> equipButtons = new();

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
            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        public void SetRows(IReadOnlyList<StartingWeaponRowPresentation> presentations)
        {
            var count = presentations?.Count ?? 0;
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

            this.WireNavigation();
            Canvas.ForceUpdateCanvases();
            this.FocusButton(equippedButton);
        }

        private void WireNavigation()
        {
            if (this.equipButtons.Count == 0)
            {
                if (this.closeButton != null)
                {
                    this.closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
                }

                return;
            }

            for (var i = 0; i < this.equipButtons.Count; i++)
            {
                var button = this.equipButtons[i];
                var navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? this.equipButtons[i - 1] : this.closeButton,
                    selectOnDown = i < this.equipButtons.Count - 1 ? this.equipButtons[i + 1] : null,
                };
                button.navigation = navigation;
            }

            if (this.closeButton != null)
            {
                this.closeButton.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnDown = this.equipButtons[0],
                };
            }
        }

        internal static int PreferredRowIndex(IReadOnlyList<StartingWeaponRowPresentation> presentations)
        {
            if (presentations == null || presentations.Count == 0)
            {
                return -1;
            }

            for (var i = 0; i < presentations.Count; i++)
            {
                if (presentations[i].IsEquipped)
                {
                    return i;
                }
            }

            return 0;
        }

        private void FocusButton(Button preferred)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            if (preferred != null && preferred.gameObject.activeInHierarchy)
            {
                eventSystem.SetSelectedGameObject(preferred.gameObject);
                return;
            }

            if (this.equipButtons.Count > 0)
            {
                eventSystem.SetSelectedGameObject(this.equipButtons[0].gameObject);
                return;
            }

            if (this.closeButton != null)
            {
                eventSystem.SetSelectedGameObject(this.closeButton.gameObject);
            }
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
    }
}
