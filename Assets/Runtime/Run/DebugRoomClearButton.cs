using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Debug clear for the active room (F6 or inspector button).
    /// </summary>
    public class DebugRoomClearButton : MonoBehaviour
    {
        [SerializeField]
        private RunController runController;

        [SerializeField]
        private KeyCode clearKey = KeyCode.F6;

        private void Awake()
        {
            if (this.runController == null)
            {
                this.runController = FindAnyObjectByType<RunController>();
            }
        }

        private void Update()
        {
            if (!Input.GetKeyDown(this.clearKey))
            {
                return;
            }

            this.ClearActiveRoom();
        }

        [Button(nameof(ClearActiveRoom))]
        [ContextMenu(nameof(ClearActiveRoom))]
        public void ClearActiveRoom()
        {
            if (this.runController == null)
            {
                this.runController = FindAnyObjectByType<RunController>();
            }

            if (this.runController == null)
            {
                Debug.LogWarning("[DebugRoomClearButton] No RunController found.", this);
                return;
            }

            this.runController.DebugClearActiveRoom();
        }
    }
}
