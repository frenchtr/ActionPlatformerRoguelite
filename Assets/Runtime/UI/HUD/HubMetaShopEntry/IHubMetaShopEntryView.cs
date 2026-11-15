using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry
{
    public interface IHubMetaShopEntryView
    {
        event Action OpenShopClicked;

        void SetVisible(bool visible);

        void SetBalance(int balance);
    }
}
