using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    public interface ITooltipView
    {
        bool IsVisible { get; }

        RectTransform Root { get; }

        void Show(TooltipContent content, RectTransform anchor);

        void Hide();
    }
}
