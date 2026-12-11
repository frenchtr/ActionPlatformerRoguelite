namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Locates the bound player for gameplay/UI consumers. Prefer a SerializeField
    /// <see cref="ScriptablePlayerService"/> over digging through ApplicationService.
    /// </summary>
    public interface IPlayerService
    {
        IPlayer Player { get; }
    }
}
