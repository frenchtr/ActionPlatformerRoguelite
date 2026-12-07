using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterCommandSource : MonoBehaviour
    {
        /// <summary>
        /// Survives a couple of physics steps so Rest/Shop LateUpdate can take a press
        /// from the same interact edge. Longer would auto-fire when walking into a site later.
        /// </summary>
        private const int InteractLatchMaxUntakenConsumes = 3;

        private bool interactLatched;
        private int interactLatchRemaining;

        public CharacterCommand LastCommand { get; private set; }

        public CharacterCommand Consume()
        {
            var command = this.OnConsume();
            this.LastCommand = command;
            if (command.InteractDown)
            {
                this.interactLatched = true;
                this.interactLatchRemaining = InteractLatchMaxUntakenConsumes;
            }
            else if (this.interactLatched)
            {
                this.interactLatchRemaining--;
                if (this.interactLatchRemaining <= 0)
                {
                    this.interactLatched = false;
                }
            }

            return command;
        }

        /// <summary>
        /// Shop and rest take the interact edge once. The latch expires after a few
        /// untaken consumes so an earlier press does not auto-fire on enter.
        /// </summary>
        public bool TryTakeInteract()
        {
            if (!this.interactLatched)
            {
                return false;
            }

            this.interactLatched = false;
            this.interactLatchRemaining = 0;
            return true;
        }

        /// <summary>
        /// Prefer the command source the movement controller is currently reading.
        /// Falls back to any enabled source on the hierarchy.
        /// </summary>
        public static CharacterCommandSource FindActiveOn(Collider hit)
        {
            if (hit == null)
            {
                return null;
            }

            var movement = hit.GetComponentInParent<CharacterMovementController>();
            if (movement != null)
            {
                var wired = movement.CommandSource;
                if (wired != null && wired.isActiveAndEnabled)
                {
                    return wired;
                }
            }

            var sources = hit.GetComponentsInParent<CharacterCommandSource>(true);
            for (var i = 0; i < sources.Length; i++)
            {
                var source = sources[i];
                if (source != null && source.isActiveAndEnabled)
                {
                    return source;
                }
            }

            return null;
        }

        protected abstract CharacterCommand OnConsume();
    }
}
