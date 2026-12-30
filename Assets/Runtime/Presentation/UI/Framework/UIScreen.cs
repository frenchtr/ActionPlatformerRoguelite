using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    public abstract class UIScreen : MonoBehaviour
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private bool pausesGameplay;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public bool PausesGameplay => this.pausesGameplay;

        public bool IsVisible { get; private set; }

        internal void ShowInternal()
        {
            this.OnWillShow();
            this.gameObject.SetActive(true);
            this.IsVisible = true;
            this.OnShown();
        }

        internal void HideInternal()
        {
            if (!this.IsVisible && !this.gameObject.activeSelf)
            {
                return;
            }

            this.OnWillHide();
            this.IsVisible = false;
            this.gameObject.SetActive(false);
            this.OnHidden();
        }

        protected virtual void OnWillShow()
        {
        }

        protected virtual void OnShown()
        {
        }

        protected virtual void OnWillHide()
        {
        }

        protected virtual void OnHidden()
        {
        }
    }
}
