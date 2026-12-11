using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Legacy dash-contact hook. Advance has no body-phase attack identity (APR-264),
    /// so enable/damage APIs stay inert.
    /// </summary>
    public class DashContactDamageModule : CharacterModule, IDashContactDamage, IDamageSource
    {
        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 1.8f, 1f);

        [SerializeField]
        private Vector3 hitboxOffset = new(0f, 1f, 0f);

        [SerializeField]
        private bool drawHitboxGizmo = true;

        public override int Priority => -1;

        public bool IsEnabled => false;

        public float Damage => 0f;

        public void Enable(float amount)
        {
        }

        public void AddDamage(float amount)
        {
        }

        public void Disable()
        {
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.3f);
            Gizmos.DrawCube(this.transform.TransformPoint(this.hitboxOffset), this.hitboxSize);
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireCube(this.transform.TransformPoint(this.hitboxOffset), this.hitboxSize);
        }
    }
}
