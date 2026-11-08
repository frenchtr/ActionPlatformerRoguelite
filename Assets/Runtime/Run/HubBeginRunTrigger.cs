using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Hub interactable that begins a run session and loads the additive-chain run shell.
    /// Mirrors <c>BeginRunInteractable</c> but is authored for the APR-20 hub stub scene.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HubBeginRunTrigger : MonoBehaviour
    {
        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition starterKit;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private bool loadOnStart;

        private bool wasTriggered;

        private void Awake()
        {
            this.ResolveDependencies();
        }

        private void Start()
        {
            if (this.loadOnStart)
            {
                this.BeginRun();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (this.wasTriggered || !this.IsPlayer(other))
            {
                return;
            }

            this.BeginRun();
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

            this.wasTriggered = true;
            this.runSession.BeginRun(this.starterKit);
            Debug.Log(
                $"[HubBeginRunTrigger] Starting run with weapon={this.runSession.WeaponId} ability={this.runSession.AbilityId}");
            RunSceneLoader.LoadRun();
        }

        private void ResolveDependencies()
        {
            if (this.runSession == null && ApplicationManager.Instance != null)
            {
                this.runSession = ApplicationManager.Instance.Service?.RunSession as RunSession;
            }

            if (this.starterKit == null)
            {
                this.starterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }
        }

        private bool IsPlayer(Collider other)
        {
            if (!string.IsNullOrEmpty(this.playerTag) && other.CompareTag(this.playerTag))
            {
                return true;
            }

            return other.GetComponentInParent<PlayerCharacterInput>() != null
                   || other.GetComponentInParent<CharacterMovementController>() != null;
        }
    }
}
