using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.CardTooltips
{
    /// <summary>
    /// Tracks controller or pointer selection and shows the matching tooltip panel.
    /// </summary>
    public sealed class CardSelectionTooltips : MonoBehaviour
    {
        private CardTooltipPanel panel;
        private System.Func<int> findSelectedIndex;
        private System.Func<int, string> describeIndex;
        private int lastIndex = -1;

        public CardTooltipPanel Panel => this.panel;

        public int SelectedIndex => this.lastIndex;

        public void Bind(
            CardTooltipPanel tooltipPanel,
            System.Func<int> findSelected,
            System.Func<int, string> describe)
        {
            this.panel = tooltipPanel;
            this.findSelectedIndex = findSelected;
            this.describeIndex = describe;
        }

        public void Refresh()
        {
            this.Tick();
        }

        private void LateUpdate()
        {
            this.Tick();
        }

        private void Tick()
        {
            if (this.panel == null || this.findSelectedIndex == null || this.describeIndex == null)
            {
                return;
            }

            var index = this.findSelectedIndex();
            if (index < 0)
            {
                return;
            }

            if (index == this.lastIndex && this.panel.IsVisible)
            {
                return;
            }

            this.lastIndex = index;
            this.panel.Show(this.describeIndex(index));
        }

        public bool TryHandleCancel()
        {
            return this.panel != null && this.panel.TryClose();
        }
    }
}
