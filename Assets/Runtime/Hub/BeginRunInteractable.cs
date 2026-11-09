using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub
{
    /// <summary>
    /// Optional interactable begin-run path composed with <see cref="Trigger"/>.
    /// Prefer <see cref="HubBeginRunTrigger"/> when the player walks through a volume.
    /// </summary>
    public class BeginRunInteractable : MonoBehaviour
    {
        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition starterKit;

        [SerializeField]
        private RunController runController;

        [SerializeField]
        private Trigger trigger;

        [SerializeField]
        private string playerTag = "Player";

        private bool wasUsed;

        private void Awake()
        {
            if (this.trigger == null)
            {
                this.trigger = this.GetComponent<Trigger>();
            }
        }

        private void OnEnable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered += this.OnEntered;
            }
        }

        private void OnDisable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnEntered;
            }
        }

        public void Interact()
        {
            this.TryBeginRun();
        }

        private void OnEntered(Collider other)
        {
            if (other == null || !other.CompareTag(this.playerTag))
            {
                return;
            }

            this.TryBeginRun();
        }

        private void TryBeginRun()
        {
            if (this.wasUsed)
            {
                return;
            }

            if (this.runController == null)
            {
                this.runController = FindAnyObjectByType<RunController>();
            }

            if (this.runSession == null || this.starterKit == null || this.runController == null)
            {
                Debug.LogError("[BeginRunInteractable] Missing run dependencies.", this);
                return;
            }

            this.wasUsed = true;
            this.runSession.BeginRun(this.starterKit);
            _ = this.runController.BeginRunAsync();
        }
    }
}
