using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    /// <summary>
    /// Shared Tooltip host. Active Boons, Trade, Conditions, and the Ability HUD read card copy through this.
    /// </summary>
    public sealed class TooltipHost : MonoBehaviour
    {
        private static TooltipHost instance;

        private TooltipView view;
        private object owner;

        public static TooltipHost Current => instance;

        public static TooltipHost Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            var root = FindRoot();
            if (root == null)
            {
                return null;
            }

            var hostObject = new GameObject("Tooltip", typeof(RectTransform), typeof(TooltipView), typeof(TooltipHost));
            var host = hostObject.GetComponent<TooltipHost>();
            host.view = hostObject.GetComponent<TooltipView>();
            root.AttachSystemContent((RectTransform)hostObject.transform);
            instance = host;
            host.view.Hide();
            return host;
        }

        public void Show(object owner, TooltipContent content, RectTransform anchor)
        {
            if (content.IsEmpty || anchor == null)
            {
                this.Hide(owner);
                return;
            }

            this.owner = owner;
            this.view?.Show(content, anchor);
        }

        public void Hide(object owner)
        {
            if (this.owner != null && owner != null && !ReferenceEquals(this.owner, owner))
            {
                return;
            }

            this.owner = null;
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static UIRoot FindRoot()
        {
            return FindAnyObjectByType<UIRoot>();
        }
    }
}
