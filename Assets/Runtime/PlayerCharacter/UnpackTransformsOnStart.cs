using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Unparents the listed transforms on Awake (world position stays).
    /// Cinemachine cameras among them get TrackingTarget set to their former parent first.
    /// </summary>
    public sealed class UnpackTransformsOnStart : MonoBehaviour
    {
        [SerializeField]
        private Transform[] transformsToUnpack = System.Array.Empty<Transform>();

        private void Awake()
        {
            if (this.transformsToUnpack == null)
            {
                return;
            }

            for (var i = 0; i < this.transformsToUnpack.Length; i++)
            {
                var target = this.transformsToUnpack[i];
                if (target == null)
                {
                    continue;
                }

                var previousParent = target.parent;
                if (previousParent != null && target.TryGetComponent<CinemachineCamera>(out var vcam))
                {
                    vcam.Target.TrackingTarget = previousParent;
                    vcam.Target.CustomLookAtTarget = false;
                }

                target.SetParent(null, true);
            }
        }
    }
}
