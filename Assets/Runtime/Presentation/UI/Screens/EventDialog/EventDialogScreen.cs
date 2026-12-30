using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    public sealed class EventDialogScreen : UIScreen
    {
        [SerializeField]
        private EventDialogView view;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private UIRoot uiRoot;

        private EventDialogPresenter presenter;
        private EventDialogContent pendingContent;
        private IReadOnlyList<string> pendingReplies;
        private Action<int> completion;

        public bool IsOpen => this.presenter != null && this.presenter.IsOpen;

        public string OpenLine => this.presenter != null ? this.presenter.Line : string.Empty;

        public IReadOnlyList<string> OpenOptions =>
            this.presenter != null ? this.presenter.Options : Array.Empty<string>();

        private void Awake()
        {
            this.EnsurePresenter();
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }

        public void Prepare(
            EventDialogContent content,
            Action<int> onChosen,
            IReadOnlyList<string> replies = null)
        {
            this.pendingContent = content;
            this.pendingReplies = replies;
            this.completion = onChosen;
        }

        public bool TryChoose(int index)
        {
            return this.presenter != null && this.presenter.TryChoose(index);
        }

        protected override void OnShown()
        {
            this.EnsurePresenter();
            if (this.presenter == null || !this.pendingContent.IsComplete)
            {
                this.completion = null;
                this.TryClose();
                return;
            }

            this.presenter.Open(this.pendingContent, this.pendingReplies);
        }

        protected override void OnHidden()
        {
            this.presenter?.Close();
        }

        private void EnsurePresenter()
        {
            if (this.presenter != null || this.view == null)
            {
                return;
            }

            this.presenter = new EventDialogPresenter(this.view, this.HandleChosen);
            this.presenter.Initialize();
        }

        private void HandleChosen(int index)
        {
            var chosen = this.completion;
            this.completion = null;
            if (!this.TryClose())
            {
                this.completion = chosen;
                if (this.pendingContent.IsComplete)
                {
                    this.presenter?.Open(this.pendingContent, this.pendingReplies);
                }

                return;
            }

            chosen?.Invoke(index);
        }

        private bool TryClose()
        {
            if (this.uiService != null && this.uiService.IsBound && this.uiService.PopOverlay(this))
            {
                return true;
            }

            var controller = this.uiRoot != null ? this.uiRoot.Controller : null;
            return controller != null && controller.PopOverlay(this);
        }
    }
}
