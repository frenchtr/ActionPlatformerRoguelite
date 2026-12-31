using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Crossroads
{
    /// <summary>Keeps Crossroads path TextMesh labels facing the gameplay camera.</summary>
    public sealed class CrossroadsPathLabelBillboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            var toCamera = this.transform.position - cam.transform.position;
            if (toCamera.sqrMagnitude < 0.0001f)
            {
                return;
            }

            this.transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
        }
    }
}
