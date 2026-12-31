using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    public interface IActiveBoonsView
    {
        void Show(IReadOnlyList<BoonIconState> icons);
    }
}
