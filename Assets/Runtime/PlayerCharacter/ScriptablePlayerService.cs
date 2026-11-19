using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// ScriptableObject bind point for the active <see cref="IPlayer"/>.
    /// <see cref="PlayerCharacter"/> registers on enable and clears on destroy.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/Player Service")]
    public sealed class ScriptablePlayerService : ScriptableObject, IPlayerService
    {
        private IPlayer player;

        public IPlayer Player => this.player;

        public void Bind(IPlayer player)
        {
            this.player = player;
        }

        /// <summary>
        /// Clears only when <paramref name="player"/> is the currently bound instance.
        /// </summary>
        public void Clear(IPlayer player)
        {
            if (ReferenceEquals(this.player, player))
            {
                this.player = null;
            }
        }
    }
}
