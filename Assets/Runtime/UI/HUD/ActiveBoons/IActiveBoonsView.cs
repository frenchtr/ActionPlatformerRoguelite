using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveBoons
{
    public interface IActiveBoonsView
    {
        void Show(IReadOnlyList<BoonIconState> icons);
    }
}
