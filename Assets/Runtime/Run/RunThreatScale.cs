using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Scales this enemy's health and outgoing damage from the room stamp.
    /// Boss health is authored at the end-of-run total, so <see cref="scaleHealth"/> stays off there
    /// while damage still follows the curve. A full weapon build (~66) is about ten swings into 640 boss health.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunThreatScale : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Off for the boss, whose health is already the end-of-run total.")]
        private bool scaleHealth = true;

        private HealthBehaviour healthBehaviour;
        private ContactDamageBehaviour contact;
        private float baseHealth = -1f;
        private float baseContact = -1f;
        private bool captured;

        public float DamageMultiplier { get; private set; } = 1f;

        private void Start()
        {
            this.ApplyFromRoom();
        }

        public void ApplyFromRoom()
        {
            var stamp = this.GetComponentInParent<RunThreatRoomStamp>(true);
            if (stamp == null || !stamp.Stamped)
            {
                return;
            }

            this.CaptureBases();
            if (!this.captured)
            {
                return;
            }

            var healthMultiplier = this.scaleHealth ? stamp.HealthMultiplier : 1f;
            var damageMultiplier = stamp.DamageMultiplier;
            this.DamageMultiplier = damageMultiplier;

            if (this.healthBehaviour?.Health != null && this.baseHealth >= 0f)
            {
                this.healthBehaviour.Health.Maximum.Base = this.baseHealth * healthMultiplier;
                this.healthBehaviour.Health.Reset();
            }

            if (this.contact != null && this.baseContact >= 0f)
            {
                this.contact.Damage = this.baseContact * damageMultiplier;
            }
        }

        private void CaptureBases()
        {
            if (this.captured)
            {
                return;
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.contact == null)
            {
                this.contact = this.GetComponent<ContactDamageBehaviour>();
            }

            if (this.healthBehaviour?.Health == null)
            {
                return;
            }

            this.baseHealth = this.healthBehaviour.Health.Maximum.Base;
            if (this.contact != null)
            {
                this.baseContact = this.contact.Damage;
            }

            this.captured = true;
        }
    }
}
