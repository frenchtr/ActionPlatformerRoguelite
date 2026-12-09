using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Gold this enemy pays when it dies. The run-level drop grant reads it off the victim.
    /// </summary>
    public sealed class EnemyGoldValue : MonoBehaviour
    {
        [SerializeField]
        [Min(0)]
        private int amount;

        public int Amount => this.amount;
    }
}
