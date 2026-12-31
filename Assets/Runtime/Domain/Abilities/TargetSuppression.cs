using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Marks a target as suppressed while a Grapple pull holds it. Enemy AI reads
    /// <see cref="IsSuppressed"/> through <c>EnemyActionGate</c> and stops acting.
    /// </summary>
    public sealed class TargetSuppression : MonoBehaviour, IAbilitySuppression
    {
        public bool IsSuppressed { get; private set; }

        public void Suppress()
        {
            this.IsSuppressed = true;
        }

        public void Release()
        {
            this.IsSuppressed = false;
        }

        public static TargetSuppression Acquire(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            var suppression = host.GetComponent<TargetSuppression>();
            if (suppression == null)
            {
                suppression = host.AddComponent<TargetSuppression>();
            }

            return suppression;
        }

        public static bool IsSuppressedOn(GameObject host)
        {
            if (host == null)
            {
                return false;
            }

            var suppression = host.GetComponentInParent<TargetSuppression>();
            return suppression != null && suppression.IsSuppressed;
        }
    }
}
