using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [RequireComponent(typeof(CinemachineCamera))]
    public class SideViewCamera : MonoBehaviour
    {
        void Start()
        {
            var virtualCamera = this.GetComponent<CinemachineCamera>();
            if (virtualCamera.Follow != null)
                return;

            var player = FindAnyObjectByType<PlayerCharacterController>();
            if (player != null)
                virtualCamera.Follow = player.transform;
        }
    }
}
