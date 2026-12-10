using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    public sealed class UILayer : MonoBehaviour
    {
        [SerializeField]
        private UILayerId layerId;
        [SerializeField]
        private GraphicRaycaster raycaster;

        public UILayerId LayerId => this.layerId;

        public RectTransform RectTransform => (RectTransform)this.transform;

        public void Configure(UILayerId id, GraphicRaycaster layerRaycaster)
        {
            this.layerId = id;
            this.raycaster = layerRaycaster;
        }

        public void SetRaycasterEnabled(bool enabled)
        {
            if (this.raycaster != null)
            {
                this.raycaster.enabled = enabled;
                return;
            }

            // The HUD layer does not own the GraphicRaycaster. The HUD prefab's
            // overlay canvas does, and that canvas sorts in front of the menus.
            var raycasters = this.GetComponentsInChildren<GraphicRaycaster>(true);
            for (var i = 0; i < raycasters.Length; i++)
            {
                if (raycasters[i] != null)
                {
                    raycasters[i].enabled = enabled;
                }
            }
        }

        public void Attach(RectTransform child)
        {
            if (child == null)
            {
                return;
            }

            child.SetParent(this.RectTransform, false);
            child.SetAsLastSibling();
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.offsetMin = Vector2.zero;
            child.offsetMax = Vector2.zero;
            child.localScale = Vector3.one;
        }
    }
}
