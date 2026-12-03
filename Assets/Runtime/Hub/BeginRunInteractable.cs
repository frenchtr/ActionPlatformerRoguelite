using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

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
        private RunController runController;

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
            // KCC has no Rigidbody, so OnTriggerEnter is unreliable — poll overlaps each physics tick.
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
            GameplaySceneContext.TryGet(out var context);
            context?.ResolveMissingReferences();

            if (this.runSession == null)
            {
                this.runSession = context?.RunSession as RunSession
                    ?? ApplicationManager.Instance?.Service?.RunSession as RunSession;
            }

            if (this.runController == null)
            {
                this.runController = context?.RunController;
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

            if (this.runController == null)
            {
                Debug.LogWarning(
                    "[BeginRunInteractable] RunController missing — enter Play from the Gameplay scene.",
                    this);
                this.ResolveDependencies();
            }

            // Run start is owned by the first Gate throat after Hub — avoid a double BeginRun.
            if (this.runController != null)
            {
                this.hasTriggered = true;
                Debug.Log(
                    "[BeginRunInteractable] Run start is owned by Hub exit Gate — ignoring interactable.",
                    this);
                return;
            }

            this.hasTriggered = true;
            Debug.LogWarning(
                "[BeginRunInteractable] RunController not found — falling back to legacy run scene load.",
                this);
            this.runSession.BeginRun(this.starterKit);
            RunSceneLoader.LoadRun();
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(this.playerTag)
                && (other.CompareTag(this.playerTag) || other.transform.root.CompareTag(this.playerTag)))
            {
                return true;
            }

            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }
    }
}
