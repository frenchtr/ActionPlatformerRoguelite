using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// How much a drawn bow slows the wielder. Tuned on the bow prefab, beside recovery.
    /// 1 leaves movement and jump alone. 0 holds them still.
    /// </summary>
    public sealed class BowDrawManeuver : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Share of move speed kept while the bow is drawn. 1 is full speed.")]
        private float moveSpeedScale = 0.35f;

        [SerializeField]
        [Tooltip("Share of jump height kept while the bow is drawn. 1 is a full jump.")]
        private float jumpHeightScale = 0.25f;

        public float MoveSpeedScale
        {
            get => this.moveSpeedScale;
            set => this.moveSpeedScale = Mathf.Max(0f, value);
        }

        public float JumpHeightScale
        {
            get => this.jumpHeightScale;
            set => this.jumpHeightScale = Mathf.Max(0f, value);
        }
    }
}
