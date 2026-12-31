using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE shared state for the throwaway ability verbs. Not production.
    /// </summary>
    public static class PrototypeAbilityRuntime
    {
        public const string SkyfallId = "prototype-skyfall";
        public const string GrappleId = "prototype-grapple";
        public const string ShadowstepId = "prototype-shadowstep";
        public const string WaltzId = "prototype-flickering-waltz";

        public static readonly string[] AbilityIds =
        {
            SkyfallId,
            GrappleId,
            ShadowstepId,
            WaltzId,
        };

        public static readonly string[] AbilityNames =
        {
            "Skyfall",
            "Grapple",
            "Shadowstep",
            "Flickering Waltz",
        };

        private static readonly List<Renderer> HiddenRenderers = new();
        private static GameObject motorLockOwner;
        private static Vector3 lockedVelocity;
        private static GameObject stealthOwner;
        private static GameObject doubleAttackOwner;
        private static bool holdsInvulnerability;
        private static Health invulnerableHealth;

        public static int SelectedIndex { get; set; }

        public static string Phase { get; set; } = "idle";

        public static string Detail { get; set; } = "";

        public static bool HidesPlayerFromEnemies => stealthOwner != null;

        public static bool NextAttackDoubled => doubleAttackOwner != null;

        public static string SelectedId => AbilityIds[Mathf.Clamp(SelectedIndex, 0, AbilityIds.Length - 1)];

        public static string SelectedName => AbilityNames[Mathf.Clamp(SelectedIndex, 0, AbilityNames.Length - 1)];

        public static void SetPhase(string phase, string detail = "")
        {
            Phase = phase ?? "idle";
            Detail = detail ?? "";
        }

        public static void LockMotor(GameObject owner, Vector3 velocity)
        {
            motorLockOwner = owner;
            lockedVelocity = velocity;
        }

        public static void UnlockMotor(GameObject owner)
        {
            if (motorLockOwner == owner || owner == null)
            {
                motorLockOwner = null;
                lockedVelocity = Vector3.zero;
            }
        }

        public static bool TryConsumeMotorLock(GameObject owner, ref Vector3 velocity)
        {
            if (motorLockOwner == null || owner == null)
            {
                return false;
            }

            if (owner != motorLockOwner && !owner.transform.IsChildOf(motorLockOwner.transform)
                && !motorLockOwner.transform.IsChildOf(owner.transform))
            {
                return false;
            }

            velocity = lockedVelocity;
            return true;
        }

        public static void SetPlayerHidden(GameObject owner, bool hidden)
        {
            if (hidden)
            {
                RestoreRenderers();
                if (owner == null)
                {
                    return;
                }

                var renderers = owner.GetComponentsInChildren<Renderer>(true);
                for (var i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i].enabled)
                    {
                        renderers[i].enabled = false;
                        HiddenRenderers.Add(renderers[i]);
                    }
                }

                return;
            }

            RestoreRenderers();
        }

        public static void SetStealth(GameObject owner, bool hidden)
        {
            stealthOwner = hidden ? owner : null;
            SetPlayerHidden(owner, hidden);
        }

        public static void ArmDoubleAttack(GameObject owner)
        {
            doubleAttackOwner = owner;
        }

        public static float ModifyNextPlayerAttack(GameObject owner, float amount)
        {
            if (doubleAttackOwner == null || owner == null)
            {
                return amount;
            }

            if (owner != doubleAttackOwner
                && !owner.transform.IsChildOf(doubleAttackOwner.transform)
                && doubleAttackOwner.transform.IsChildOf(owner.transform) == false
                && owner.transform.root != doubleAttackOwner.transform.root)
            {
                return amount;
            }

            doubleAttackOwner = null;
            SetStealth(owner.transform.root.gameObject, false);
            SetPhase("shadowstep", "double attack spent");
            return amount * 2f;
        }

        public static void GrantInvulnerability(GameObject owner)
        {
            ReleaseInvulnerability();
            var health = owner != null
                ? owner.GetComponent<HealthBehaviour>() ?? owner.GetComponentInParent<HealthBehaviour>()
                : null;
            if (health?.Health == null)
            {
                return;
            }

            health.Health.AddInvulnerabilitySource();
            invulnerableHealth = health.Health;
            holdsInvulnerability = true;
        }

        public static void ReleaseInvulnerability()
        {
            if (!holdsInvulnerability || invulnerableHealth == null)
            {
                holdsInvulnerability = false;
                invulnerableHealth = null;
                return;
            }

            invulnerableHealth.RemoveInvulnerabilitySource();
            holdsInvulnerability = false;
            invulnerableHealth = null;
        }

        public static void ClearTransient(GameObject owner)
        {
            UnlockMotor(owner);
            SetStealth(owner, false);
            SetPlayerHidden(owner, false);
            ReleaseInvulnerability();
            doubleAttackOwner = null;
            PrototypeEnemyLock.ReleaseAll();
        }

        private static void RestoreRenderers()
        {
            for (var i = 0; i < HiddenRenderers.Count; i++)
            {
                if (HiddenRenderers[i] != null)
                {
                    HiddenRenderers[i].enabled = true;
                }
            }

            HiddenRenderers.Clear();
        }
    }

    /// <summary>PROTOTYPE freeze / pull / knockback for enemy bodies.</summary>
    public sealed class PrototypeEnemyLock : MonoBehaviour
    {
        private static readonly List<PrototypeEnemyLock> Live = new();

        private float remaining;
        private AICommandBridge bridge;
        private Behaviour agent;

        public static void Stun(IHasHealth target, float seconds)
        {
            var body = Resolve(target);
            if (body == null)
            {
                return;
            }

            body.remaining = Mathf.Max(body.remaining, seconds);
            body.Freeze(true);
        }

        public static void Hold(IHasHealth target)
        {
            var body = Resolve(target);
            body?.Freeze(true);
        }

        public static void Release(IHasHealth target)
        {
            var component = AsComponent(target);
            var body = component != null ? component.GetComponent<PrototypeEnemyLock>() : null;
            body?.Freeze(false);
        }

        public static void ReleaseAll()
        {
            for (var i = Live.Count - 1; i >= 0; i--)
            {
                Live[i]?.Freeze(false);
            }
        }

        public static void PullToward(IHasHealth target, Vector3 destination, float speed, float deltaTime)
        {
            var component = AsComponent(target);
            if (component == null)
            {
                return;
            }

            Hold(target);
            var here = component.transform.position;
            var next = Vector3.MoveTowards(here, destination, Mathf.Max(0.1f, speed) * deltaTime);
            next.z = here.z;
            Teleport(component.gameObject, next);
        }

        public static void KnockAway(IHasHealth target, Vector3 center, float distance)
        {
            var component = AsComponent(target);
            if (component == null)
            {
                return;
            }

            var here = component.transform.position;
            var sign = here.x >= center.x ? 1f : -1f;
            if (Mathf.Abs(here.x - center.x) < 0.05f)
            {
                sign = 1f;
            }

            var dest = here + new Vector3(sign * distance, 0f, 0f);
            Teleport(component.gameObject, dest);
        }

        public static void Teleport(GameObject body, Vector3 destination)
        {
            if (body == null)
            {
                return;
            }

            var movement = body.GetComponent<CharacterMovementController>()
                ?? body.GetComponentInParent<CharacterMovementController>();
            if (movement != null)
            {
                movement.QueueTeleport(destination);
                return;
            }

            body.transform.position = destination;
        }

        private static PrototypeEnemyLock Resolve(IHasHealth target)
        {
            var component = AsComponent(target);
            if (component == null)
            {
                return null;
            }

            var body = component.GetComponent<PrototypeEnemyLock>()
                ?? component.gameObject.AddComponent<PrototypeEnemyLock>();
            if (!Live.Contains(body))
            {
                Live.Add(body);
            }

            return body;
        }

        private static Component AsComponent(IHasHealth target)
        {
            return target as Component;
        }

        private void Awake()
        {
            this.bridge = this.GetComponent<AICommandBridge>();
            this.agent = this.GetComponent<BehaviorGraphAgent>();
        }

        private void Update()
        {
            if (this.remaining <= 0f)
            {
                return;
            }

            this.bridge?.Stop();
            this.remaining -= UnityEngine.Time.deltaTime;
            if (this.remaining <= 0f)
            {
                this.Freeze(false);
            }
        }

        private void Freeze(bool frozen)
        {
            if (this.bridge == null)
            {
                this.bridge = this.GetComponent<AICommandBridge>();
            }

            if (this.agent == null)
            {
                this.agent = this.GetComponent<BehaviorGraphAgent>();
            }

            this.bridge?.Stop();
            if (this.agent != null)
            {
                this.agent.enabled = !frozen;
            }

            if (!frozen)
            {
                this.remaining = 0f;
                Live.Remove(this);
            }
        }
    }
}
