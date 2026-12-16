using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker
{
    /// <summary>
    /// Full frontal block for the Blocker horde enemy. Opens on combat verbs
    /// (telegraph through recovery) and when a guard break window is active.
    /// Rear hits are not mitigated (APR-231); committed swings shatter the guard (APR-244).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyGuardBehaviour : MonoBehaviour, IIncomingDamageMitigator, IBreakableGuard
    {
        [SerializeField]
        private HealthBehaviour health;

        [SerializeField]
        private AICommandBridge commandBridge;

        [SerializeField]
        private PlayerTargetSensor targetSensor;

        private AICombatBehaviourBase[] combatBehaviours = System.Array.Empty<AICombatBehaviourBase>();
        private bool registeredMitigator;
        private float breakRemaining;

        public bool IsGuarding =>
            this.isActiveAndEnabled && this.breakRemaining <= 0f && !this.AnyCombatRunning();

        private void Awake()
        {
            this.ResolveReferences();
        }

        private void OnEnable()
        {
            this.ResolveReferences();
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.UnregisterMitigator();
        }

        private void Update()
        {
            this.Tick(Time.deltaTime);
        }

        /// <summary>
        /// Advances the break window and faces the player while the guard is up.
        /// EditMode tests call this directly because <see cref="Update"/> does not run.
        /// </summary>
        public void Tick(float deltaTime)
        {
            this.TryRegisterMitigator();

            if (this.breakRemaining > 0f)
            {
                this.breakRemaining = Mathf.Max(0f, this.breakRemaining - Mathf.Max(0f, deltaTime));
            }

            if (!this.IsGuarding)
            {
                return;
            }

            var target = this.targetSensor != null ? this.targetSensor.PlayerTarget : null;
            if (target != null)
            {
                this.commandBridge?.FaceTarget(target);
            }
        }

        public void Break(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }

            this.breakRemaining = Mathf.Max(this.breakRemaining, duration);
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (!this.IsGuarding || amount <= 0f)
            {
                return amount;
            }

            if (BackstabDamage.IsBehind(source, this))
            {
                return amount;
            }

            return 0f;
        }

        private bool AnyCombatRunning()
        {
            for (var i = 0; i < this.combatBehaviours.Length; i++)
            {
                var combat = this.combatBehaviours[i];
                if (combat != null && combat.IsRunning)
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolveReferences()
        {
            if (this.health == null)
            {
                this.health = this.GetComponent<HealthBehaviour>()
                    ?? this.GetComponentInChildren<HealthBehaviour>(true);
            }

            if (this.commandBridge == null)
            {
                this.commandBridge = this.GetComponent<AICommandBridge>()
                    ?? this.GetComponentInChildren<AICommandBridge>(true);
            }

            if (this.targetSensor == null)
            {
                this.targetSensor = this.GetComponent<PlayerTargetSensor>()
                    ?? this.GetComponentInChildren<PlayerTargetSensor>(true);
            }

            this.combatBehaviours = this.GetComponents<AICombatBehaviourBase>();
            if (this.combatBehaviours == null)
            {
                this.combatBehaviours = System.Array.Empty<AICombatBehaviourBase>();
            }
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredMitigator || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddDamageMitigator(this);
            this.registeredMitigator = true;
        }

        private void UnregisterMitigator()
        {
            if (!this.registeredMitigator || this.health?.Health == null)
            {
                this.registeredMitigator = false;
                return;
            }

            this.health.Health.RemoveDamageMitigator(this);
            this.registeredMitigator = false;
        }
    }
}
