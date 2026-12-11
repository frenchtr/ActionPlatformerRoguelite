namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Published when the player-defeat Timeline says the shot is over.
    /// The run summary waits for this. A later boss reaction can delay the publish;
    /// this story does not play a taunt.
    /// </summary>
    public readonly struct PlayerDefeatCompletedSignal
    {
    }
}
