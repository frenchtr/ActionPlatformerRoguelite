using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Hub begin-run composed with <see cref="Trigger"/> — starts the additive encounter chain in-place.
    /// </summary>
    public class HubBeginRunTrigger : MonoBehaviour
    {
        [Header("Dependencies")]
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

        [SerializeField]
        private bool loadOnStart;

        private bool wasTriggered;

        private void Awake()
        {
            this.ResolveDependencies();
        }

        private void OnEnable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered += this.OnTriggerEntered;
            }
        }

        private void OnDisable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnTriggerEntered;
            }
        }

        private void Start()
        {
            if (this.loadOnStart)
            {
                this.BeginRun();
            }
        }

        public void BeginRun()
        {
            if (this.wasTriggered)
            {
                return;
            }

            this.ResolveDependencies();

            if (this.runSession == null)
            {
                Debug.LogError("[HubBeginRunTrigger] RunSession is not assigned.", this);
                return;
            }

            if (this.starterKit == null)
            {
                Debug.LogError("[HubBeginRunTrigger] StarterKit is not assigned.", this);
                return;
            }

            if (this.runController == null)
            {
                Debug.LogError("[HubBeginRunTrigger] RunController is not assigned.", this);
                return;
            }

            this.wasTriggered = true;
            this.runSession.BeginRun(this.starterKit);
            _ = this.runController.BeginRunAsync();
        }

        private void OnTriggerEntered(Collider other)
        {
            if (this.wasTriggered || other == null || !other.CompareTag(this.playerTag))
            {
                return;
            }

            this.BeginRun();
        }

        private void ResolveDependencies()
        {
            if (this.trigger == null)
            {
                this.trigger = this.GetComponent<Trigger>();
            }

            if (this.runController == null)
            {
                this.runController = FindAnyObjectByType<RunController>();
            }
        }
    }
}
