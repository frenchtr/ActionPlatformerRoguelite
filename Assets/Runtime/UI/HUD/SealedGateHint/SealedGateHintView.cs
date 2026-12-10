using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.SealedGateHint
{
    public sealed class SealedGateHintView : MonoBehaviour, ISealedGateHintView
    {
        public const string Copy = "Clear the room first";

        [SerializeField]
        private GameObject root;

        [SerializeField]
        private TMP_Text labelText;

        private void Awake()
        {
            if (this.root == null || this.root == this.gameObject)
            {
                var panel = this.transform.Find("Panel");
                this.root = panel != null ? panel.gameObject : this.gameObject;
            }

            this.Hide();
        }

        public void Show()
        {
            if (this.labelText != null)
            {
                this.labelText.text = Copy;
                this.labelText.color = DialogChromePalette.Ink;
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
