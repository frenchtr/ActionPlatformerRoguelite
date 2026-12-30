using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ActiveBoons
{
    public interface IActiveBoonsView
    {
        void Show(IReadOnlyList<BoonIconState> icons);
    }
}
