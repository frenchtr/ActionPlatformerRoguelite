using System;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Skyfall: vanish with i-frames, aim a ground mark with left/right,
    /// then plunge onto it. The camera follows the mark. Impact sticks a held landing pose.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class PrototypeSkyfallDelivery : MonoBehaviour, IAbilityDelivery
    {
        private enum Step
        {
            Idle,
            Leap,
            Aim,
            Plunge,
            Settle,
        }

        [SerializeField]
        private float leapSeconds = 0.18f;

        [SerializeField]
        private float aimSeconds = 1f;

        [SerializeField]
        private float aimSpeed = 14f;

        [SerializeField]
        private float plungeHeight = 8f;

        [SerializeField]
        private float plungeStartSpeed = 72f;

        [SerializeField]
        private float plungeAccel = 28f;

        [SerializeField]
        private float impactRadius = 2.8f;

        [SerializeField]
        private float knockDistance = 3.2f;

        [SerializeField]
        private float knockSeconds = 0.62f;

        [SerializeField]
        private float knockHeight = 1.45f;

        [SerializeField]
        private float damage = 55f;

        [SerializeField]
        private float settleSeconds = 0.68f;

        [SerializeField]
        private float landSquash = 0.74f;

        private Step step;
        private float timer;
        private float plungeElapsed;
        private Vector3 mark;
        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;
        private GameObject marker;
        private CharacterMovementController movement;
        private Animator animator;
        private Transform visualRoot;
        private Vector3 visualScale;
        private bool landPoseHeld;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            var owner = context?.Owner;
            if (owner == null)
            {
                onComplete?.Invoke();
                return;
            }

            this.movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            this.ResolveVisual(owner);
            DestroyOrphanMarks();
            if (!PrototypeAbilityWorld.TryGroundAt(
                    owner,
                    owner.transform.position.x,
                    owner.transform.position.z,
                    owner.transform.position.y,
                    out this.mark))
            {
                this.mark = owner.transform.position;
            }

            this.marker = PrototypeAbilityWorld.MakeMarker(
                "PROTOTYPE Skyfall Mark",
                this.mark + Vector3.up * 0.05f,
                new Vector3(this.impactRadius * 2f, 0.08f, 1.2f),
                new Color(1f, 0.55f, 0.15f, 0.9f));
            this.step = Step.Leap;
            this.timer = this.leapSeconds;
            PrototypeAbilityRuntime.GrantInvulnerability(owner);
            PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
            PrototypeAbilityRuntime.SetPlayerCollision(owner, false);
            PrototypeAbilityRuntime.SetPlayerHidden(owner, true);
            PrototypeAbilityRuntime.FollowCamera(this.marker.transform);
            PrototypeAbilityRuntime.SetPhase("skyfall-leap", "i-frames — vanished");
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (this.step == Step.Idle)
            {
                return;
            }

            this.context = context ?? this.context;
            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            var owner = this.context?.Owner;
            if (owner == null)
            {
                this.Finish();
                return;
            }

            var dt = Mathf.Max(0f, deltaTime);
            this.timer -= dt;
            switch (this.step)
            {
                case Step.Leap:
                    PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
                    if (this.timer <= 0f)
                    {
                        this.step = Step.Aim;
                        this.timer = this.aimSeconds;
                        PrototypeAbilityRuntime.SetPhase("skyfall-aim", "left/right moves the landing mark");
                    }

                    break;

                case Step.Aim:
                    this.SlideMark(owner, dt);
                    PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
                    PrototypeAbilityRuntime.SetPhase(
                        "skyfall-aim",
                        $"mark x={this.mark.x:0.00}  t={Mathf.Max(0f, this.timer):0.00}");
                    if (this.timer <= 0f)
                    {
                        this.BeginPlunge(owner);
                    }

                    break;

                case Step.Plunge:
                    var speed = this.PlungeSpeed();
                    var next = owner.transform.position + Vector3.down * this.PlungeDrop(dt);
                    if (next.y <= this.mark.y)
                    {
                        next.y = this.mark.y;
                        next.x = this.mark.x;
                        this.Teleport(next);
                        this.Impact(owner);
                        this.BeginSettle(owner);
                        return;
                    }

                    this.Teleport(new Vector3(this.mark.x, next.y, owner.transform.position.z));
                    PrototypeAbilityRuntime.LockMotor(owner, Vector3.down * speed);
                    PrototypeAbilityRuntime.SetPhase("skyfall-plunge", $"y={next.y:0.00} v={speed:0.0}");
                    break;

                case Step.Settle:
                    if (!PrototypeAbilityRuntime.IsPlayerGrounded(owner))
                    {
                        this.SnapToGround(owner);
                    }

                    if (PrototypeAbilityRuntime.IsPlayerGrounded(owner))
                    {
                        PrototypeAbilityRuntime.SetPlayerCollision(owner, true);
                    }

                    PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
                    PrototypeAbilityRuntime.SetPhase(
                        "skyfall-land",
                        $"grounded={PrototypeAbilityRuntime.IsPlayerGrounded(owner)} t={Mathf.Max(0f, this.timer):0.00}");
                    if (PrototypeAbilityRuntime.IsPlayerGrounded(owner) && this.timer <= 0f)
                    {
                        this.Finish();
                    }
                    else if (this.timer <= -0.35f)
                    {
                        this.SnapToGround(owner);
                        this.Finish();
                    }

                    break;
            }
        }

        public void Stop(AbilityContext context)
        {
            this.context = context ?? this.context;
            var owner = this.context?.Owner;
            if (owner != null && this.step != Step.Idle)
            {
                this.SnapToGround(owner);
            }

            this.Finish();
        }

        private void OnDestroy()
        {
            if (this.step == Step.Idle && this.marker == null && !this.landPoseHeld)
            {
                return;
            }

            var owner = this.context?.Owner;
            if (owner != null)
            {
                this.SnapToGround(owner);
            }

            this.Finish();
        }

        private void SlideMark(GameObject owner, float deltaTime)
        {
            var moveX = ReadMoveX();
            if (Mathf.Abs(moveX) > 0.01f)
            {
                var nextX = this.mark.x + moveX * this.aimSpeed * deltaTime;
                if (PrototypeAbilityWorld.TryGroundAt(
                        owner,
                        nextX,
                        this.mark.z,
                        this.mark.y,
                        out var grounded))
                {
                    this.mark = grounded;
                }
            }

            if (this.marker != null)
            {
                this.marker.transform.position = this.mark + Vector3.up * 0.05f;
            }
        }

        private void BeginPlunge(GameObject owner)
        {
            var apex = this.mark + Vector3.up * this.plungeHeight;
            this.Teleport(apex);
            PrototypeAbilityRuntime.ForcePlayerUnground(owner);
            PrototypeAbilityRuntime.SetPlayerHidden(owner, false);
            PrototypeAbilityRuntime.LockMotor(owner, Vector3.down * this.plungeStartSpeed);
            this.step = Step.Plunge;
            this.plungeElapsed = 0f;
            PrototypeAbilityRuntime.SetPhase("skyfall-plunge", $"y={apex.y:0.00}");
        }

        private void BeginSettle(GameObject owner)
        {
            this.SnapToGround(owner);
            PrototypeAbilityRuntime.SetPlayerHidden(owner, false);
            PrototypeAbilityRuntime.SetPlayerCollision(owner, true);
            PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
            this.step = Step.Settle;
            this.timer = this.settleSeconds;
            this.BeginLandPose();
            this.SpawnShockwave();
            PrototypeAbilityRuntime.SetPhase("skyfall-land", "stuck the landing");
        }

        private void LateUpdate()
        {
            if (this.step == Step.Settle)
            {
                this.HoldLandPose();
            }
        }

        private void ResolveVisual(GameObject owner)
        {
            var character = owner.GetComponent<CharacterAnimator>()
                ?? owner.GetComponentInChildren<CharacterAnimator>(true);
            this.animator = ReadField<Animator>(character, "animator")
                ?? owner.GetComponent<Animator>()
                ?? owner.GetComponentInChildren<Animator>(true);
            var visual = ReadField<Transform>(character, "visualRoot")
                ?? owner.transform.Find("Visual");
            this.visualRoot = visual != null && visual != owner.transform ? visual : null;
            this.visualScale = this.visualRoot != null ? this.visualRoot.localScale : Vector3.one;
        }

        private void BeginLandPose()
        {
            this.landPoseHeld = true;
            this.HoldLandPose();
        }

        private void HoldLandPose()
        {
            if (!this.landPoseHeld)
            {
                return;
            }

            if (this.animator != null)
            {
                this.animator.SetFloat(CharacterAnimationParameters.GroundedWeight, 0f);
                this.animator.SetFloat(CharacterAnimationParameters.AirborneWeight, 1f);
                this.animator.SetFloat(CharacterAnimationParameters.LocomotionWeight, 0f);
                this.animator.SetFloat(CharacterAnimationParameters.VerticalSpeed, CharacterAnimationPose.FallSpeed);
                this.animator.SetBool(CharacterAnimationParameters.IsGrounded, false);
            }

            if (this.visualRoot != null)
            {
                var squash = Mathf.Clamp(this.landSquash, 0.45f, 1f);
                this.visualRoot.localScale = new Vector3(
                    this.visualScale.x * (2f - squash),
                    this.visualScale.y * squash,
                    this.visualScale.z * (2f - squash));
            }
        }

        private void RestoreLandPose()
        {
            if (!this.landPoseHeld)
            {
                return;
            }

            if (this.visualRoot != null)
            {
                this.visualRoot.localScale = this.visualScale;
            }

            this.landPoseHeld = false;
        }

        private void SpawnShockwave()
        {
            SignatureAbilityPulseFeedback.Play(
                this.mark + Vector3.up * 0.2f,
                this.impactRadius,
                new Color(0.35f, 0.85f, 1f, 0.55f),
                0.35f);
        }

        private void SnapToGround(GameObject owner)
        {
            var x = this.mark.x;
            var z = owner.transform.position.z;
            if (PrototypeAbilityWorld.TryGroundAt(owner, x, z, this.mark.y, out var grounded))
            {
                this.mark = grounded;
            }

            this.Teleport(new Vector3(this.mark.x, this.mark.y, z));
        }

        private void Teleport(Vector3 position)
        {
            if (this.movement == null)
            {
                return;
            }

            this.movement.Motor?.SetPosition(position);
            this.movement.QueueTeleport(position);
        }

        private float PlungeSpeed()
        {
            return this.plungeStartSpeed * Mathf.Exp(this.plungeAccel * this.plungeElapsed);
        }

        private float PlungeDrop(float deltaTime)
        {
            var accel = Mathf.Max(0.01f, this.plungeAccel);
            var drop = (this.plungeStartSpeed / accel)
                * Mathf.Exp(accel * this.plungeElapsed)
                * (Mathf.Exp(accel * deltaTime) - 1f);
            this.plungeElapsed += deltaTime;
            return drop;
        }

        private void Impact(GameObject owner)
        {
            var self = PrototypeAbilityWorld.FindPlayerHealth(owner);
            var enemies = PrototypeAbilityWorld.FindEnemies(owner);
            var hits = 0;
            for (var i = 0; i < enemies.Count; i++)
            {
                var component = enemies[i] as Component;
                if (component == null || enemies[i].Health == null)
                {
                    continue;
                }

                var delta = component.transform.position - this.mark;
                delta.z = 0f;
                if (delta.magnitude > this.impactRadius)
                {
                    continue;
                }

                enemies[i].Health.TakeDamage(this.context?.Caster, this.damage, null);
                PrototypeEnemyLock.KnockAway(
                    enemies[i],
                    this.mark,
                    this.knockDistance,
                    this.knockSeconds,
                    this.knockHeight);
                hits++;
            }

            PrototypeAbilityRuntime.PunchCamera(owner, new Vector3(0f, -1.8f, 0f));
            PrototypeAbilityRuntime.SetPhase("skyfall-impact", $"hits={hits} self={(self != null)}");
            this.applyEffects?.Invoke();
        }

        private void Finish()
        {
            if (this.step == Step.Idle
                && this.marker == null
                && this.onComplete == null
                && !this.landPoseHeld)
            {
                return;
            }

            var owner = this.context?.Owner;
            this.RestoreLandPose();
            if (owner != null)
            {
                PrototypeAbilityRuntime.SetPlayerHidden(owner, false);
                PrototypeAbilityRuntime.SetPlayerCollision(owner, true);
                PrototypeAbilityRuntime.UnlockMotor(owner);
                PrototypeAbilityRuntime.ReleaseInvulnerability();
                PrototypeAbilityRuntime.RestoreCameraFollow(owner.transform);
            }
            else
            {
                PrototypeAbilityRuntime.ClearTransient(null);
            }

            if (this.marker != null)
            {
                Destroy(this.marker);
                this.marker = null;
            }

            this.step = Step.Idle;
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
        }

        private static void DestroyOrphanMarks()
        {
            var marks = FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (var i = 0; i < marks.Length; i++)
            {
                if (marks[i] != null && marks[i].name == "PROTOTYPE Skyfall Mark")
                {
                    Destroy(marks[i].gameObject);
                }
            }
        }

        private static T ReadField<T>(object target, string fieldName)
            where T : class
        {
            if (target == null)
            {
                return null;
            }

            var field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            return field != null ? field.GetValue(target) as T : null;
        }

        private static float ReadMoveX()
        {
            var x = 0f;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    x -= 1f;
                }

                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    x += 1f;
                }
            }

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                x += gamepad.leftStick.x.ReadValue();
            }

            return Mathf.Clamp(x, -1f, 1f);
        }
    }
}
