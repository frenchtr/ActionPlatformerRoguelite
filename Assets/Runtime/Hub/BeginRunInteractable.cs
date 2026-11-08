using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub
{
    [RequireComponent(typeof(Collider))]
    public sealed class BeginRunInteractable : MonoBehaviour
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition starterKit;

        [SerializeField]
        private string playerTag = "Player";

        private Collider triggerCollider;
        private bool hasTriggered;

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }

            this.ResolveDependencies();
        }

        private void Reset()
        {
            var collider = this.GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }
        }

        private void FixedUpdate()
        {
            if (this.hasTriggered || this.triggerCollider == null)
            {
                return;
            }

            var box = this.triggerCollider as BoxCollider;
            int hitCount;
            if (box != null)
            {
                var worldCenter = this.transform.TransformPoint(box.center);
                var halfExtents = Vector3.Scale(box.size * 0.5f, this.transform.lossyScale);
                hitCount = Physics.OverlapBoxNonAlloc(
                    worldCenter,
                    halfExtents,
                    OverlapBuffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }
            else
            {
                hitCount = Physics.OverlapSphereNonAlloc(
                    this.triggerCollider.bounds.center,
                    this.triggerCollider.bounds.extents.magnitude,
                    OverlapBuffer,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hitCount; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit != null && this.IsPlayer(hit))
                {
                    this.BeginRunFromPlayer();
                    return;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (this.hasTriggered || !this.IsPlayer(other))
            {
                return;
            }

            this.BeginRunFromPlayer();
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

        private void BeginRunFromPlayer()
        {
            if (this.hasTriggered)
            {
                return;
            }

            this.ResolveDependencies();

            if (this.runSession == null)
            {
                Debug.LogError("[BeginRunInteractable] RunSession is not assigned.", this);
                return;
            }

            if (this.starterKit == null)
            {
                Debug.LogError("[BeginRunInteractable] StarterKit is not assigned.", this);
                return;
            }

            this.hasTriggered = true;
            this.runSession.BeginRun(this.starterKit);
            Debug.Log(
                $"[BeginRunInteractable] Starting run with weapon={this.runSession.WeaponId} ability={this.runSession.AbilityId}");

            // Prefer seamless in-scene run (Hub shell). Fall back to Single-load only if no controller is present.
            var runController = Object.FindFirstObjectByType<RunController>();
            if (runController != null)
            {
                _ = runController.BeginRunAsync();
                return;
            }

            RunSceneLoader.LoadRun();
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
