using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using KinematicCharacterController;
using Unity.Behavior;
using Unity.Cinemachine;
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
        private static readonly List<Renderer> CloakedRenderers = new();
        private static readonly List<Material[]> CloakedMaterials = new();
        private static GameObject motorLockOwner;
        private static Vector3 lockedVelocity;
        private static GameObject stealthOwner;
        private static GameObject doubleAttackOwner;
        private static bool holdsInvulnerability;
        private static Health invulnerableHealth;
        private static Material cloakMaterial;
        private static CinemachineCamera followCamera;
        private static Transform previousFollow;
        private static KinematicCharacterMotor collisionMotor;

        public static int SelectedIndex { get; set; }

        public static string Phase { get; set; } = "idle";

        public static string Detail { get; set; } = "";

        public static bool HidesPlayerFromEnemies => stealthOwner != null;

        public static bool NextAttackDoubled => doubleAttackOwner != null;

        public static int ShadowstepStage { get; set; } = 1;

        public static bool SuppressStealthBreakFromAttack { get; set; }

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

        public static void SetPlayerCollision(GameObject owner, bool enabled)
        {
            if (!enabled)
            {
                RestoreCollision();
                var motor = ResolveMotor(owner);
                if (motor == null)
                {
                    return;
                }

                motor.SetCapsuleCollisionsActivation(false);
                motor.SetMovementCollisionsSolvingActivation(false);
                collisionMotor = motor;
                return;
            }

            RestoreCollision();
        }

        public static bool IsPlayerGrounded(GameObject owner)
        {
            var motor = ResolveMotor(owner);
            return motor != null && motor.GroundingStatus.IsStableOnGround;
        }

        public static void ForcePlayerUnground(GameObject owner)
        {
            ResolveMotor(owner)?.ForceUnground();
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
            SetPlayerCloaked(owner, hidden);
        }

        public static bool PlayerRenderersVisible
        {
            get
            {
                if (CloakedRenderers.Count == 0)
                {
                    return stealthOwner == null;
                }

                for (var i = 0; i < CloakedRenderers.Count; i++)
                {
                    if (CloakedRenderers[i] != null && CloakedRenderers[i].enabled)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public static string CloakShaderName
        {
            get
            {
                if (CloakedRenderers.Count == 0 || CloakedRenderers[0] == null)
                {
                    return "";
                }

                var material = CloakedRenderers[0].sharedMaterial;
                return material != null && material.shader != null ? material.shader.name : "";
            }
        }

        public static void ArmDoubleAttack(GameObject owner)
        {
            doubleAttackOwner = owner;
        }

        public static float ModifyNextPlayerAttack(GameObject owner, float amount)
        {
            NotifyPlayerAttacked(owner);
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

        public static void NotifyPlayerAttacked(GameObject owner)
        {
            if (SuppressStealthBreakFromAttack || !HidesPlayerFromEnemies || owner == null)
            {
                return;
            }

            SetStealth(owner.transform.root.gameObject, false);
        }

        public static void PerformWeaponAttack(GameObject owner)
        {
            if (owner == null)
            {
                return;
            }

            var weapon = owner.GetComponent<WeaponModule>()
                ?? owner.GetComponentInParent<WeaponModule>()
                ?? owner.GetComponentInChildren<WeaponModule>();
            var ability = weapon != null ? weapon.ActiveAbility : null;
            if (ability == null || ability.State != AbilityState.Idle || ability.Trigger == null)
            {
                return;
            }

            SuppressStealthBreakFromAttack = true;
            ability.Trigger.Pull();
            if (ability.Trigger is ChargeOnHoldTrigger)
            {
                ability.Trigger.Release();
            }

            SuppressStealthBreakFromAttack = false;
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

        public static void FollowCamera(Transform target)
        {
            var camera = ResolveFollowCamera();
            if (camera == null || target == null)
            {
                return;
            }

            if (previousFollow == null)
            {
                previousFollow = camera.Follow;
            }

            camera.Follow = target;
        }

        public static void RestoreCameraFollow(Transform fallback)
        {
            var camera = ResolveFollowCamera();
            if (camera != null)
            {
                camera.Follow = previousFollow != null ? previousFollow : fallback;
            }

            previousFollow = null;
        }

        public static void PunchCamera(GameObject owner, Vector3 velocity)
        {
            CinemachineImpulseSource source = null;
            if (owner != null)
            {
                source = owner.GetComponent<CinemachineImpulseSource>()
                    ?? owner.GetComponentInChildren<CinemachineImpulseSource>();
            }

            if (source == null)
            {
                var camera = ResolveFollowCamera();
                if (camera != null)
                {
                    source = camera.GetComponent<CinemachineImpulseSource>()
                        ?? camera.GetComponentInChildren<CinemachineImpulseSource>();
                }
            }

            source?.GenerateImpulseWithVelocity(velocity);
        }

        public static Transform CameraFollowTarget
        {
            get
            {
                var camera = ResolveFollowCamera();
                return camera != null ? camera.Follow : null;
            }
        }

        public static void ClearTransient(GameObject owner)
        {
            UnlockMotor(owner);
            RestoreCollision();
            SetStealth(owner, false);
            SetPlayerCloaked(owner, false);
            SetPlayerHidden(owner, false);
            RestoreCameraFollow(owner != null ? owner.transform : null);
            ReleaseInvulnerability();
            doubleAttackOwner = null;
            ShadowstepStage = 1;
            SuppressStealthBreakFromAttack = false;
            PrototypeEnemyLock.ReleaseAll();
        }

        private static void RestoreCollision()
        {
            if (collisionMotor != null)
            {
                collisionMotor.SetCapsuleCollisionsActivation(true);
                collisionMotor.SetMovementCollisionsSolvingActivation(true);
            }

            collisionMotor = null;
        }

        private static KinematicCharacterMotor ResolveMotor(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            return owner.GetComponent<KinematicCharacterMotor>()
                ?? owner.GetComponentInParent<KinematicCharacterMotor>()
                ?? owner.GetComponentInChildren<KinematicCharacterMotor>();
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

        private static void SetPlayerCloaked(GameObject owner, bool cloaked)
        {
            RestoreCloak();
            if (!cloaked || owner == null)
            {
                return;
            }

            var material = CloakMaterial();
            if (material == null)
            {
                return;
            }

            var renderers = owner.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                {
                    continue;
                }

                CloakedRenderers.Add(renderer);
                CloakedMaterials.Add(renderer.sharedMaterials);
                var cloakedSlots = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                for (var slot = 0; slot < cloakedSlots.Length; slot++)
                {
                    cloakedSlots[slot] = material;
                }

                renderer.sharedMaterials = cloakedSlots;
            }
        }

        private static void RestoreCloak()
        {
            for (var i = 0; i < CloakedRenderers.Count; i++)
            {
                if (CloakedRenderers[i] != null && CloakedMaterials[i] != null)
                {
                    CloakedRenderers[i].sharedMaterials = CloakedMaterials[i];
                }
            }

            CloakedRenderers.Clear();
            CloakedMaterials.Clear();
        }

        private static CinemachineCamera ResolveFollowCamera()
        {
            if (followCamera != null)
            {
                return followCamera;
            }

            followCamera = Object.FindAnyObjectByType<CinemachineCamera>();
            return followCamera;
        }

        private static Material CloakMaterial()
        {
            if (cloakMaterial != null)
            {
                return cloakMaterial;
            }

            var shader = Shader.Find("ActionPlatformerRoguelite/Prototype/ShadowstepCloak");
            if (shader == null)
            {
                return null;
            }

            cloakMaterial = new Material(shader)
            {
                name = "PROTOTYPE Shadowstep Cloak",
                hideFlags = HideFlags.HideAndDontSave,
            };
            return cloakMaterial;
        }
    }

    /// <summary>PROTOTYPE freeze / pull / knockback for enemy bodies.</summary>
    public sealed class PrototypeEnemyLock : MonoBehaviour
    {
        private static readonly List<PrototypeEnemyLock> Live = new();

        private float remaining;
        private AICommandBridge bridge;
        private Behaviour agent;
        private bool knocking;
        private float knockElapsed;
        private float knockDuration;
        private float knockHeight;
        private Vector3 knockStart;
        private Vector3 knockEnd;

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
                Live[i]?.CancelKnock();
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

        public static void KnockAway(
            IHasHealth target,
            Vector3 center,
            float distance,
            float seconds = 0f,
            float height = 0f)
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
            dest.z = here.z;
            if (seconds <= 0.01f)
            {
                Teleport(component.gameObject, dest);
                return;
            }

            var body = Resolve(target);
            if (body == null)
            {
                Teleport(component.gameObject, dest);
                return;
            }

            body.BeginKnock(here, dest, seconds, height);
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

        private void BeginKnock(Vector3 start, Vector3 end, float seconds, float height)
        {
            this.knocking = true;
            this.knockElapsed = 0f;
            this.knockDuration = Mathf.Max(0.05f, seconds);
            this.knockHeight = Mathf.Max(0f, height);
            this.knockStart = start;
            this.knockEnd = end;
            this.remaining = Mathf.Max(this.remaining, this.knockDuration);
            this.Freeze(true);
        }

        private void CancelKnock()
        {
            this.knocking = false;
            this.knockElapsed = 0f;
            this.knockDuration = 0f;
        }

        private void TickKnock()
        {
            if (!this.knocking)
            {
                return;
            }

            this.knockElapsed += UnityEngine.Time.deltaTime;
            var t = Mathf.Clamp01(this.knockElapsed / this.knockDuration);
            var eased = t * t * (3f - 2f * t);
            var next = Vector3.Lerp(this.knockStart, this.knockEnd, eased);
            next.y = this.knockStart.y + Mathf.Sin(t * Mathf.PI) * this.knockHeight;
            next.z = this.knockStart.z;
            Teleport(this.gameObject, next);
            if (t < 1f)
            {
                return;
            }

            this.knocking = false;
            Teleport(this.gameObject, this.knockEnd);
        }

        private void Update()
        {
            this.TickKnock();
            if (this.remaining <= 0f && !this.knocking)
            {
                return;
            }

            this.bridge?.Stop();
            if (this.remaining > 0f)
            {
                this.remaining -= UnityEngine.Time.deltaTime;
            }

            if (this.remaining <= 0f && !this.knocking)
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
