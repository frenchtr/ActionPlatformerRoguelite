using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Points a shoulder-elbow-hand chain at a target. The elbow bends toward the pole.
    /// </summary>
    public static class TwoBoneIk
    {
        public static void Solve(Transform root, Transform mid, Transform tip, Vector3 target, Vector3 pole)
        {
            if (root == null || mid == null || tip == null)
            {
                return;
            }

            var rootPos = root.position;
            var midPos = mid.position;
            var tipPos = tip.position;
            var upperLen = (midPos - rootPos).magnitude;
            var lowerLen = (tipPos - midPos).magnitude;
            if (upperLen < 0.0001f || lowerLen < 0.0001f)
            {
                return;
            }

            var toTarget = target - rootPos;
            var distance = toTarget.magnitude;
            if (distance < 0.0001f)
            {
                return;
            }

            var reach = Mathf.Min(distance, upperLen + lowerLen - 0.0001f);
            toTarget = toTarget.normalized * reach;
            var cosUpper = (upperLen * upperLen) + (reach * reach) - (lowerLen * lowerLen);
            cosUpper /= 2f * upperLen * reach;
            var upperAngle = Mathf.Acos(Mathf.Clamp(cosUpper, -1f, 1f)) * Mathf.Rad2Deg;

            var poleDir = pole - rootPos;
            var planeNormal = Vector3.Cross(toTarget, poleDir);
            if (planeNormal.sqrMagnitude < 0.0000001f)
            {
                planeNormal = Vector3.Cross(toTarget, Vector3.up);
            }

            if (planeNormal.sqrMagnitude < 0.0000001f)
            {
                planeNormal = Vector3.Cross(toTarget, Vector3.right);
            }

            planeNormal.Normalize();
            var upperDir = Quaternion.AngleAxis(upperAngle, planeNormal) * toTarget.normalized;
            var currentUpper = midPos - rootPos;
            if (currentUpper.sqrMagnitude < 0.0000001f || upperDir.sqrMagnitude < 0.0000001f)
            {
                return;
            }

            root.rotation = Quaternion.FromToRotation(currentUpper, upperDir) * root.rotation;
            var currentLower = tip.position - mid.position;
            var desiredLower = (rootPos + toTarget) - mid.position;
            if (currentLower.sqrMagnitude < 0.0000001f || desiredLower.sqrMagnitude < 0.0000001f)
            {
                return;
            }

            mid.rotation = Quaternion.FromToRotation(currentLower, desiredLower) * mid.rotation;
        }
    }
}
