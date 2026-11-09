using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Room coordinator composed with <see cref="LevelModule"/>. Owns clear criteria and signals.
    /// </summary>
    public class Room : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField]
        private RoomType roomType = RoomType.Horde;

        [SerializeField]
        private string roomId;

        [Header("Dependencies")]
        [SerializeField]
        private LevelModule levelModule;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private Trigger enterTrigger;

        [SerializeField]
        private RoomClearTarget[] clearTargets = Array.Empty<RoomClearTarget>();

        private IRoomClearCriteria criteria;
        private bool wasActivated;
        private bool wasCleared;

        private ISignalBus Bus => this.signalBus;

        public RoomType RoomType => this.roomType;

        public string RoomId => this.roomId;

        public LevelModule LevelModule => this.levelModule;

        public bool HasForwardExit => RoomClearCriteriaFactory.HasForwardExit(this.roomType);

        public bool IsActivated => this.wasActivated;

        public bool IsCleared => this.wasCleared;

        public event Action<Room> Cleared;

        public event Action<Room> PlayerEntered;

        public void Configure(RoomType type, string id = null)
        {
            this.roomType = type;
            if (!string.IsNullOrEmpty(id))
            {
                this.roomId = id;
            }
        }

        public void Activate()
        {
            if (this.wasActivated)
            {
                return;
            }

            this.wasActivated = true;
            this.ResolveDependencies();
            this.criteria = RoomClearCriteriaFactory.Create(this.roomType);
            this.BindClearTargets();
            this.criteria.Met += this.OnCriteriaMet;
            this.criteria.Activate();
        }

        public void ForceClear()
        {
            if (this.wasCleared)
            {
                return;
            }

            this.OnCriteriaMet();
        }

        private void Awake()
        {
            this.ResolveDependencies();
        }

        private void OnEnable()
        {
            if (this.enterTrigger != null)
            {
                this.enterTrigger.Entered += this.OnEnterTriggerEntered;
            }
        }

        private void OnDisable()
        {
            if (this.enterTrigger != null)
            {
                this.enterTrigger.Entered -= this.OnEnterTriggerEntered;
            }

            if (this.criteria != null)
            {
                this.criteria.Met -= this.OnCriteriaMet;
                this.criteria.Dispose();
                this.criteria = null;
            }
        }

        private void ResolveDependencies()
        {
            if (this.levelModule == null)
            {
                this.levelModule = this.GetComponent<LevelModule>();
            }

            if (string.IsNullOrEmpty(this.roomId))
            {
                this.roomId = this.gameObject.name;
            }
        }

        private void BindClearTargets()
        {
            if (this.criteria is not KillTargetsClearCriteria killCriteria)
            {
                return;
            }

            if (this.clearTargets == null || this.clearTargets.Length == 0)
            {
                this.clearTargets = this.GetComponentsInChildren<RoomClearTarget>(true);
            }

            foreach (var target in this.clearTargets)
            {
                target?.Bind(killCriteria);
            }
        }

        private void OnCriteriaMet()
        {
            if (this.wasCleared)
            {
                return;
            }

            this.wasCleared = true;
            this.Bus?.Publish(new RoomClearedSignal
            {
                Room = this,
                RoomType = this.roomType,
                RoomId = this.roomId,
            });
            this.Cleared?.Invoke(this);
        }

        private void OnEnterTriggerEntered(Collider other)
        {
            if (other == null || !other.CompareTag("Player"))
            {
                return;
            }

            this.PlayerEntered?.Invoke(this);
        }
    }
}
