using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [RequireComponent(typeof(CinemachineCamera))]
    public class SideViewCamera : MonoBehaviour
    {
        private void Start()
        {
            var virtualCamera = this.GetComponent<CinemachineCamera>();
            if (virtualCamera.Follow != null)
            {
                return;
            }

            var player = FindAnyObjectByType<CharacterMovementController>();
            if (player != null)
            {
                virtualCamera.Follow = player.transform;
            }
        }
    }
}
