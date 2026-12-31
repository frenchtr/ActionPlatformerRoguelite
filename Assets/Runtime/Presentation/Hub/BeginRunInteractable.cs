using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Hub
{
    /// <summary>
    /// Legacy Hub interactable. Under the Gameplay shell, run start is owned by the Hub exit Gate;
    /// this component must not reload Gameplay via <see cref="RunSceneLoader.LoadRun"/>.
    /// </summary>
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
            if (this.starterKit == null)
            {
                this.starterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }

            if (this.runController == null)
            {
                // Additive Hub cannot SerializeField Gameplay's RunController — resolve once across loaded scenes.
                this.runController = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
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

            // Gameplay shell owns begin-run via Hub exit Gate. Never LoadRun() while Gameplay is resident —
            // that Single-loads Gameplay and reloads Hub, causing an infinite overlap loop.
            if (this.runController != null || this.IsGameplayShellLoaded())
            {
                this.hasTriggered = true;
                Debug.Log(
                    "[BeginRunInteractable] Run start is owned by Hub exit Gate — ignoring interactable.",
                    this);
                return;
            }

            this.hasTriggered = true;
            Debug.LogWarning(
                "[BeginRunInteractable] Gameplay shell not loaded — falling back to legacy run scene load.",
                this);
            this.runSession.BeginRun(this.starterKit);
            RunSceneLoader.LoadRun();
        }

        private bool IsGameplayShellLoaded()
        {
            var gameplayName = RunSceneLoader.ResolveGameplaySceneName();
            if (string.IsNullOrEmpty(gameplayName))
            {
                return false;
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.name == gameplayName)
                {
                    return true;
                }
            }

            return false;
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
