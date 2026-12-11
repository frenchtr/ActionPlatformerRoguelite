namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RunCurrency
{
    public interface IRunCurrencyView
    {
        void SetGold(int balance);

        void SetMetaCurrency(int balance);

        void SetVisible(bool visible);
    }
}
