using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Halo-style camo silhouette while Shadowstep Stage 1 cloak is active.
    /// Shows the authored camo visual in place of the player's normal look and
    /// hides it again as soon as the cloak breaks.
    /// </summary>
    public sealed class ShadowstepCamoVisual : MonoBehaviour
    {
        [SerializeField]
        private ShadowstepDelivery controller;

        [SerializeField]
        private GameObject camoVisual;

        public bool CamoVisible => this.camoVisual != null && this.camoVisual.activeSelf;

        private void Update()
        {
            this.Apply();
        }

        public void Apply()
        {
            if (this.camoVisual == null)
            {
                return;
            }

            var cloaked = this.controller != null && this.controller.IsCloaked;
            if (this.camoVisual.activeSelf != cloaked)
            {
                this.camoVisual.SetActive(cloaked);
            }
        }
    }
}
