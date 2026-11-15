using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt
{
    public sealed class InteractPromptView : MonoBehaviour, IInteractPromptView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private TMP_Text labelText;

        private void Awake()
        {
            // Prefer a child panel so the composition-root GameObject stays active.
            if (this.root == null || this.root == this.gameObject)
            {
                var panel = this.transform.Find("Panel");
                this.root = panel != null ? panel.gameObject : this.gameObject;
            }

            this.Hide();
        }

        public void Show(string label)
        {
            if (this.labelText != null)
            {
                this.labelText.text = label ?? string.Empty;
            }

            if (this.root != null && !this.root.activeSelf)
            {
                this.root.SetActive(true);
            }
        }

        public void Hide()
        {
            if (this.root != null && this.root.activeSelf)
            {
                this.root.SetActive(false);
            }
        }
    }
}
