using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterCommandSource : MonoBehaviour
    {
        private bool interactLatched;

        public CharacterCommand LastCommand { get; private set; }

        public CharacterCommand Consume()
        {
            var command = this.OnConsume();
            this.LastCommand = command;
            if (command.InteractDown)
            {
                this.interactLatched = true;
            }

            return command;
        }

        /// <summary>
        /// Shop and rest take the interact edge once. Later consumes do not clear it
        /// until something takes it, so a press is not lost between physics steps.
        /// </summary>
        public bool TryTakeInteract()
        {
            if (!this.interactLatched)
            {
                return false;
            }

            this.interactLatched = false;
            return true;
        }

        protected abstract CharacterCommand OnConsume();
    }
}
