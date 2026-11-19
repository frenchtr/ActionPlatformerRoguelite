using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Keeps boss combat dormant until the run unlocks the boss room (preceding Gate)
    /// or the player enters an already-unlocked room. Prefetch can load Boss early;
    /// without this the Behavior graph would fight off-screen.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class BossEncounterActivator : MonoBehaviour, IDormantEncounter
    {
        [SerializeField]
        private RoomModule room;

        [SerializeField]
        private Behaviour[] combatBehaviours;

        [SerializeField]
        [Tooltip("Optional. When unset, PlayerRoot is taken from ApplicationService at arm time.")]
        private Transform player;

        private bool armed;

        public bool IsArmed => this.armed;

        public bool IsDormant => !this.armed;

        private void Awake()
        {
            this.ResolveReferences();

            if (this.room == null)
            {
                Debug.LogWarning(
                    "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.",
                    this);
                this.Arm();
                return;
            }

            this.SetCombatEnabled(false);
        }

        public void Wake()
        {
            this.Arm();
        }

        private void OnEnable()
        {
            if (this.room != null)
            {
                this.room.PlayerEntered += this.OnRoomPlayerEntered;
            }
        }

        private void Start()
        {
            if (!this.armed
                && this.room != null
                && this.room.InhabitantsUnlocked
                && this.room.IsPlayerInside())
            {
                this.Arm();
            }
        }

        private void OnDisable()
        {
            if (this.room != null)
            {
                this.room.PlayerEntered -= this.OnRoomPlayerEntered;
            }
        }

        /// <summary>
        /// Enables boss combat. Safe to call more than once.
        /// </summary>
        public void Arm()
        {
            if (this.armed)
            {
                return;
            }

            this.armed = true;
            this.InjectPlayerIntoController();
            this.SetCombatEnabled(true);
            Debug.Log("[BossEncounterActivator] Boss armed — inhabitants unlocked / player entered", this);
        }

        private void InjectPlayerIntoController()
        {
            var playerRoot = this.player;
            if (playerRoot == null)
            {
                playerRoot = ApplicationManager.Instance?.Service?.PlayerRoot;
            }

            if (playerRoot == null)
            {
                return;
            }

            this.player = playerRoot;
            var controller = this.GetComponent<BossController>();
            controller?.SetPlayer(playerRoot);
        }

        private void OnRoomPlayerEntered(RoomModule entered)
        {
            if (this.room != null && !this.room.InhabitantsUnlocked)
            {
                return;
            }

            this.Arm();
        }

        private void ResolveReferences()
        {
            if (this.room == null)
            {
                this.room = this.GetComponentInParent<RoomModule>(true) ?? this.FindRoomInSameScene();
            }

            if (this.combatBehaviours == null || this.combatBehaviours.Length == 0)
            {
                this.combatBehaviours = this.CollectCombatBehaviours();
            }
        }

        private RoomModule FindRoomInSameScene()
        {
            var scene = this.gameObject.scene;
            if (!scene.IsValid())
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var candidate = roots[i].GetComponent<RoomModule>()
                    ?? roots[i].GetComponentInChildren<RoomModule>(true);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private Behaviour[] CollectCombatBehaviours()
        {
            var list = new List<Behaviour>(3);

            var controller = this.GetComponent<BossController>();
            if (controller != null)
            {
                list.Add(controller);
            }

            var contact = this.GetComponent<BossContactDamage>();
            if (contact != null)
            {
                list.Add(contact);
            }

            var agent = this.GetComponent("BehaviorGraphAgent") as Behaviour;
            if (agent != null)
            {
                list.Add(agent);
            }

            return list.ToArray();
        }

        private void SetCombatEnabled(bool enabled)
        {
            if (this.combatBehaviours == null)
            {
                return;
            }

            for (var i = 0; i < this.combatBehaviours.Length; i++)
            {
                var behaviour = this.combatBehaviours[i];
                if (behaviour != null)
                {
                    behaviour.enabled = enabled;
                }
            }
        }
    }
}
