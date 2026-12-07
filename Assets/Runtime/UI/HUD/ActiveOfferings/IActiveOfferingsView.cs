using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public interface IActiveOfferingsView
    {
        void Show(IReadOnlyList<OfferingIconState> icons);
    }
}
