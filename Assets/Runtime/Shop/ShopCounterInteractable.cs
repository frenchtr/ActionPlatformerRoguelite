using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Shop counter: while the player stands in the trigger, press Interact (E) to open the shop overlay.
    /// Lives in the kitbash Shop room on the APR-20 encounter chain.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ShopCounterInteractable : MonoBehaviour
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private GameObject promptRoot;

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }

            this.SetPromptVisible(false);
        }

        private void OnEnable()
        {
            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", throwIfNotFound: false);
            this.interact = map?.FindAction("Interact", throwIfNotFound: false);
            this.interact?.Enable();
        }

        private void OnDisable()
        {
            this.interact = null;
            this.playerInRange = false;
            this.SetPromptVisible(false);
        }

        private void Update()
        {
            this.RefreshPlayerInRange();

            if (!this.playerInRange)
            {
                this.SetPromptVisible(false);
                return;
            }

            this.SetPromptVisible(true);

            if (this.interact != null && this.interact.WasPressedThisFrame())
            {
                this.TryOpenShop();
            }
        }

        private void RefreshPlayerInRange()
        {
            this.playerInRange = false;
            if (this.triggerCollider == null)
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
                    this.playerInRange = true;
                    return;
                }
            }
        }

        private void TryOpenShop()
        {
            var root = this.uiRoot != null
                ? this.uiRoot
                : Object.FindFirstObjectByType<UIRoot>();

            if (root == null)
            {
                Debug.LogWarning("[ShopCounterInteractable] UIRoot missing; cannot open shop.", this);
                return;
            }

            if (!root.PushShop())
            {
                Debug.LogWarning("[ShopCounterInteractable] Shop screen is not wired on UIRoot.", this);
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (this.promptRoot != null && this.promptRoot.activeSelf != visible)
            {
                this.promptRoot.SetActive(visible);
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
