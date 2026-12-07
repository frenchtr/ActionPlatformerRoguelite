using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public interface IActiveOfferingsView
    {
        void Show(IReadOnlyList<Sprite> icons);
    }
}
