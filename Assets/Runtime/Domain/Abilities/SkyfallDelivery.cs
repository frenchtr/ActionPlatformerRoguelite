using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Skyfall cast driver: hand camera follow to a mark anchor, launch with i-frames,
    /// slide the mark along the ground, plunge on an exponential curve, hold the landing
    /// until the slam shake is nearly settled, then restore control and collision.
    /// </summary>
    public sealed class SkyfallDelivery : MonoBehaviour, IAbilityDelivery
    {
        [Header("Timing")]
        [SerializeField]
        private float leapDuration = 0.18f;

        [SerializeField]
        private float leapHeight = 10f;

        [SerializeField]
        private float markLeadDistance = 2f;

        [SerializeField]
        private float aimDuration = 1f;

        [SerializeField]
        private float landHold = 0.22f;

        [Header("Aim")]
        [SerializeField]
        private float aimSlideSpeed = 12f;

        [SerializeField]
        private float plungeHeight = 12f;

        [Header("Plunge")]
        [SerializeField]
        private float plungeStartSpeed = 72f;

        [SerializeField]
        private float plungeAccel = 28f;

        [Header("Impact")]
        [SerializeField]
        private float impactRadius = 2.8f;

        [SerializeField]
        private float impactHeightOffset = 0.5f;

        [SerializeField]
        private float kickForce = 1.8f;

        [Header("Arena")]
        [SerializeField]
        private float arenaFallbackHalfWidth = 14f;

        [SerializeField]
        private float arenaEdgePadding = 0.5f;

        [SerializeField]
        private float wallProbeHeight = 1f;

        [SerializeField]
        private float wallProbeDistance = 80f;

        [SerializeField]
        private float groundProbeHeight = 2f;

        [SerializeField]
        private float groundProbeDistance = 8f;

        [SerializeField]
        private LayerMask worldMask = ~0;

        private readonly List<Renderer> hiddenRenderers = new();
        private readonly List<bool> hiddenRendererStates = new();

        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;

        private GameObject owner;
        private Transform ownerTransform;
        private CharacterMovementController movement;
        private HealthBehaviour health;
        private ISkyfallCamera camera;
        private GameObject markAnchor;
        private bool cameraFollowing;
        private bool invulnerabilityHeld;
        private bool lockHeld;
        private bool visualsCaptured;

        private Vector3 castPosition;
        private float castZ;
        private float groundY;
        private float markX;
        private float markY;
        private float leapRemaining;
        private float leapElapsed;
        private float aimRemaining;
        private float plungeElapsed;
        private float landRemaining;
        private int facingSign = 1;

        public SkyfallPhase Phase { get; private set; } = SkyfallPhase.Idle;

        public bool IsActive => this.Phase != SkyfallPhase.Idle;

        public bool HasActiveMark { get; private set; }

        public Vector3 MarkPosition { get; private set; }

        public Vector3 ImpactPosition { get; private set; }

        public Vector3 CastPosition => this.castPosition;

        public int ImpactSerial { get; private set; }

        public bool IsPlayerHidden { get; private set; }

        public bool IsControlLocked => this.IsActive;

        public bool IsCollisionLocked => this.IsActive;

        public float ArenaMinX { get; private set; }

        public float ArenaMaxX { get; private set; }

        public float LeapDuration
        {
            get => this.leapDuration;
            set => this.leapDuration = Mathf.Max(0f, value);
        }

        public float LeapHeight
        {
            get => this.leapHeight;
            set => this.leapHeight = Mathf.Max(0f, value);
        }

        public float MarkLeadDistance
        {
            get => this.markLeadDistance;
            set => this.markLeadDistance = Mathf.Max(0f, value);
        }

        public float AimDuration
        {
            get => this.aimDuration;
            set => this.aimDuration = Mathf.Max(0f, value);
        }

        public float AimSlideSpeed
        {
            get => this.aimSlideSpeed;
            set => this.aimSlideSpeed = Mathf.Max(0f, value);
        }

        public float PlungeHeight
        {
            get => this.plungeHeight;
            set => this.plungeHeight = Mathf.Max(0f, value);
        }

        public float PlungeStartSpeed
        {
            get => this.plungeStartSpeed;
            set => this.plungeStartSpeed = Mathf.Max(0.01f, value);
        }

        public float PlungeAccel
        {
            get => this.plungeAccel;
            set => this.plungeAccel = Mathf.Max(0.0001f, value);
        }

        public float ImpactRadius
        {
            get => this.impactRadius;
            set => this.impactRadius = Mathf.Max(0.05f, value);
        }

        /// <summary>
        /// Live impact radius. Authored <see cref="ImpactRadius"/> plus Ability Radius.
        /// Ability Power does not change this value. Height stays authored.
        /// </summary>
        public float ResolvedImpactRadius
        {
            get
            {
                var scaling = AbilityScaling.Find(this);
                if (scaling == null)
                {
                    return this.impactRadius;
                }

                var owner = this.context?.Owner ?? this.owner;
                if (owner == null)
                {
                    owner = this.transform.root != null ? this.transform.root.gameObject : this.gameObject;
                }

                return scaling.ResolveRadius(owner, this.impactRadius);
            }
        }

        public float ImpactHeightOffset
        {
            get => this.impactHeightOffset;
            set => this.impactHeightOffset = value;
        }

        public float LandHold
        {
            get => this.landHold;
            set => this.landHold = Mathf.Max(0f, value);
        }

        public float KickForce
        {
            get => this.kickForce;
            set => this.kickForce = Mathf.Max(0f, value);
        }

        public float ArenaFallbackHalfWidth
        {
            get => this.arenaFallbackHalfWidth;
            set => this.arenaFallbackHalfWidth = Mathf.Max(0f, value);
        }

        public float ArenaEdgePadding
        {
            get => this.arenaEdgePadding;
            set => this.arenaEdgePadding = Mathf.Max(0f, value);
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.owner = context?.Owner;
            if (this.owner == null)
            {
                this.Finish();
                return;
            }

            this.ClampSerialized();
            this.ownerTransform = this.owner.transform;
            this.movement = this.owner.GetComponent<CharacterMovementController>()
                ?? this.owner.GetComponentInParent<CharacterMovementController>();
            this.health = this.owner.GetComponent<HealthBehaviour>()
                ?? this.owner.GetComponentInParent<HealthBehaviour>();
            this.camera = this.ResolveCamera();

            this.castPosition = this.ownerTransform.position;
            this.castZ = this.castPosition.z;
            this.facingSign = ResolveFacingSign(context);
            this.ResolveArenaAndGround();
            this.markX = this.castPosition.x + (this.facingSign * this.markLeadDistance);
            this.markY = this.groundY;
            this.ClampMarkToArena();
            this.RefreshMarkGround();

            this.CaptureVisuals();
            this.GrantInvulnerability();
            this.SetPlayerLocked(true);
            this.BeginCameraFollow();

            this.Phase = SkyfallPhase.Leap;
            this.leapRemaining = this.leapDuration;
            this.leapElapsed = 0f;
            this.HasActiveMark = true;
            if (this.leapDuration <= 0f)
            {
                this.EnterAim();
            }
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (this.Phase == SkyfallPhase.Idle)
            {
                return;
            }

            this.context = context ?? this.context;
            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            var dt = Mathf.Max(0f, deltaTime);

            switch (this.Phase)
            {
                case SkyfallPhase.Leap:
                    this.TickLeap(dt);
                    break;

                case SkyfallPhase.Aim:
                    this.TickAim(dt);
                    break;

                case SkyfallPhase.Plunge:
                    this.TickPlunge(dt);
                    break;

                case SkyfallPhase.Land:
                    this.landRemaining -= dt;
                    if (this.landRemaining <= 0f)
                    {
                        this.Finish();
                    }

                    break;
            }
        }

        public void Stop(AbilityContext context)
        {
            if (this.Phase == SkyfallPhase.Idle)
            {
                return;
            }

            this.context = context ?? this.context;
            this.Finish();
        }

        private void TickLeap(float dt)
        {
            this.leapElapsed += dt;
            this.leapRemaining -= dt;
            var duration = Mathf.Max(0.0001f, this.leapDuration);
            var progress = Mathf.Clamp01(this.leapElapsed / duration);
            var remaining = 1f - progress;
            var height = this.leapHeight * (1f - (remaining * remaining));
            this.MovePlayer(new Vector3(
                Mathf.Lerp(this.castPosition.x, this.markX, progress),
                this.castPosition.y + height,
                this.castZ));
            this.UpdateAnchor(dt, snap: false);
            if (this.leapRemaining <= 0f)
            {
                this.EnterAim();
            }
        }

        private void EnterAim()
        {
            this.Phase = SkyfallPhase.Aim;
            this.aimRemaining = this.aimDuration;
            this.HasActiveMark = true;
            this.SetPlayerHidden(true);
            this.RefreshMarkGround();
            this.UpdateAnchor(0f, snap: true);
            if (this.aimDuration <= 0f)
            {
                this.EnterPlunge();
            }
        }

        private void TickAim(float dt)
        {
            var move = this.context != null ? this.context.MoveInput : 0f;
            if (Mathf.Abs(move) > 0.01f)
            {
                var direction = move > 0f ? 1f : -1f;
                this.markX = Mathf.Clamp(
                    this.markX + (direction * this.aimSlideSpeed * dt),
                    this.ArenaMinX,
                    this.ArenaMaxX);
                this.RefreshMarkGround();
                this.UpdateAnchor(dt, snap: true);
            }

            this.aimRemaining -= dt;
            if (this.aimRemaining <= 0f)
            {
                this.EnterPlunge();
            }
        }

        private void EnterPlunge()
        {
            this.Phase = SkyfallPhase.Plunge;
            this.HasActiveMark = true;
            this.plungeElapsed = 0f;
            this.SetPlayerHidden(false);
            var startY = this.markY + this.plungeHeight;
            this.MovePlayer(new Vector3(this.markX, startY, this.castZ));
            this.UpdateAnchor(0f, snap: true);
        }

        private void TickPlunge(float dt)
        {
            this.plungeElapsed += dt;
            var remaining = SkyfallPlunge.HeightRemaining(
                this.plungeHeight,
                this.plungeElapsed,
                this.plungeStartSpeed,
                this.plungeAccel);
            this.MovePlayer(new Vector3(this.markX, this.markY + remaining, this.castZ));
            if (remaining <= 0f)
            {
                this.Impact();
            }
        }

        private void Impact()
        {
            this.Phase = SkyfallPhase.Land;
            this.landRemaining = this.landHold;
            this.MovePlayer(new Vector3(this.markX, this.markY, this.castZ));
            this.HasActiveMark = false;
            this.EndCameraFollow();
            this.camera?.Kick(this.kickForce);

            this.ImpactPosition = new Vector3(
                this.markX,
                this.markY + this.impactHeightOffset,
                this.castZ);
            this.ImpactSerial++;

            if (this.context != null && this.context.Ability != null)
            {
                var aim = this.context.AimData;
                aim.Origin = this.ImpactPosition;
                aim.Direction = Vector3.right * this.facingSign;
                aim.Radius = this.ResolvedImpactRadius;
                this.context.AimData = aim;
                this.context.Ability.ResolveTargets(this.context);
            }

            if (this.owner != null)
            {
                var rules = this.owner.GetComponent<BoonRulesBehaviour>()
                    ?? this.owner.GetComponentInParent<BoonRulesBehaviour>();
                rules?.State.NoteSkyfallLand();
            }

            this.applyEffects?.Invoke();
            if (this.landHold <= 0f)
            {
                this.Finish();
            }
        }

        private void Finish()
        {
            if (this.Phase == SkyfallPhase.Idle && !this.invulnerabilityHeld && !this.lockHeld)
            {
                return;
            }

            this.Restore();
            this.Phase = SkyfallPhase.Idle;
            this.HasActiveMark = false;

            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
        }

        private void Restore()
        {
            this.SetPlayerHidden(false);
            this.ReleaseInvulnerability();
            this.SetPlayerLocked(false);
            this.EndCameraFollow();
            this.DestroyAnchor();
        }

        private void ResolveArenaAndGround()
        {
            var minX = this.castPosition.x - this.arenaFallbackHalfWidth;
            var maxX = this.castPosition.x + this.arenaFallbackHalfWidth;
            var probeOrigin = this.castPosition + (Vector3.up * this.wallProbeHeight);

            if (this.TryProbeWall(probeOrigin, Vector3.left, out var left))
            {
                minX = left + this.arenaEdgePadding;
            }

            if (this.TryProbeWall(probeOrigin, Vector3.right, out var right))
            {
                maxX = right - this.arenaEdgePadding;
            }

            if (minX > maxX)
            {
                minX = maxX = (minX + maxX) * 0.5f;
            }

            this.ArenaMinX = minX;
            this.ArenaMaxX = maxX;
            this.groundY = this.ResolveGroundY(this.castPosition);
        }

        private bool TryProbeWall(Vector3 origin, Vector3 direction, out float wallX)
        {
            wallX = 0f;
            var hits = Physics.RaycastAll(
                origin,
                direction,
                this.wallProbeDistance,
                this.worldMask,
                QueryTriggerInteraction.Ignore);
            var best = float.PositiveInfinity;
            var found = false;
            for (var i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (!this.IsWorldHit(hit.collider) || hit.distance >= best)
                {
                    continue;
                }

                best = hit.distance;
                wallX = hit.point.x;
                found = true;
            }

            return found;
        }

        private float ResolveGroundY(Vector3 position)
        {
            var origin = new Vector3(position.x, position.y + this.groundProbeHeight, position.z);
            var hits = Physics.RaycastAll(
                origin,
                Vector3.down,
                this.groundProbeDistance,
                this.worldMask,
                QueryTriggerInteraction.Ignore);
            var best = float.PositiveInfinity;
            var found = false;
            var surfaceY = position.y;
            for (var i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (!this.IsWorldHit(hit.collider) || hit.normal.y < 0.5f || hit.distance >= best)
                {
                    continue;
                }

                best = hit.distance;
                surfaceY = hit.point.y;
                found = true;
            }

            return found ? surfaceY : position.y;
        }

        private void RefreshMarkGround()
        {
            this.markY = this.ResolveGroundY(new Vector3(this.markX, this.groundY, this.castZ));
            this.MarkPosition = new Vector3(this.markX, this.markY, this.castZ);
        }

        private void ClampMarkToArena()
        {
            this.markX = Mathf.Clamp(this.markX, this.ArenaMinX, this.ArenaMaxX);
        }

        private bool IsWorldHit(Collider collider)
        {
            if (collider == null || !collider.enabled || collider.isTrigger)
            {
                return false;
            }

            if (this.ownerTransform != null && collider.transform.IsChildOf(this.ownerTransform))
            {
                return false;
            }

            return collider.GetComponentInParent<IHasHealth>() == null;
        }

        private void CaptureVisuals()
        {
            this.hiddenRenderers.Clear();
            this.hiddenRendererStates.Clear();
            if (this.owner == null)
            {
                return;
            }

            var renderers = this.owner.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || renderer.transform.IsChildOf(this.transform))
                {
                    continue;
                }

                this.hiddenRenderers.Add(renderer);
                this.hiddenRendererStates.Add(renderer.enabled);
            }

            this.visualsCaptured = true;
        }

        private void SetPlayerHidden(bool hidden)
        {
            if (hidden)
            {
                if (this.IsPlayerHidden)
                {
                    return;
                }

                this.IsPlayerHidden = true;
                for (var i = 0; i < this.hiddenRenderers.Count; i++)
                {
                    if (this.hiddenRenderers[i] != null)
                    {
                        this.hiddenRenderers[i].enabled = false;
                    }
                }

                return;
            }

            if (!this.IsPlayerHidden)
            {
                return;
            }

            this.IsPlayerHidden = false;
            for (var i = 0; i < this.hiddenRenderers.Count; i++)
            {
                if (this.hiddenRenderers[i] != null)
                {
                    this.hiddenRenderers[i].enabled = this.hiddenRendererStates[i];
                }
            }

            if (this.visualsCaptured)
            {
                this.hiddenRenderers.Clear();
                this.hiddenRendererStates.Clear();
                this.visualsCaptured = false;
            }
        }

        private void GrantInvulnerability()
        {
            if (this.invulnerabilityHeld || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddInvulnerabilitySource();
            this.invulnerabilityHeld = true;
        }

        private void ReleaseInvulnerability()
        {
            if (!this.invulnerabilityHeld || this.health?.Health == null)
            {
                this.invulnerabilityHeld = false;
                return;
            }

            this.health.Health.RemoveInvulnerabilitySource();
            this.invulnerabilityHeld = false;
        }

        private void SetPlayerLocked(bool locked)
        {
            this.lockHeld = locked;
            if (this.movement == null)
            {
                return;
            }

            this.movement.MovementSuspended = locked;
            this.movement.CollisionSuspended = locked;
        }

        private void MovePlayer(Vector3 position)
        {
            position.z = this.castZ;
            if (this.movement != null)
            {
                this.movement.TeleportTo(position);
                return;
            }

            if (this.ownerTransform != null)
            {
                this.ownerTransform.position = position;
            }
        }

        private ISkyfallCamera ResolveCamera()
        {
            if (this.owner != null)
            {
                var onOwner = this.owner.GetComponent<ISkyfallCamera>()
                    ?? this.owner.GetComponentInParent<ISkyfallCamera>();
                if (onOwner != null)
                {
                    return onOwner;
                }
            }

            var behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is ISkyfallCamera found)
                {
                    return found;
                }
            }

            return null;
        }

        private void BeginCameraFollow()
        {
            if (this.camera == null || this.cameraFollowing)
            {
                return;
            }

            this.markAnchor = new GameObject("SkyfallMarkAnchor");
            this.markAnchor.transform.position = this.ownerTransform != null
                ? this.ownerTransform.position
                : this.MarkPosition;
            this.camera.Follow(this.markAnchor.transform);
            this.cameraFollowing = true;
        }

        private void UpdateAnchor(float deltaTime, bool snap)
        {
            if (this.markAnchor == null)
            {
                return;
            }

            if (snap || deltaTime <= 0f)
            {
                this.markAnchor.transform.position = this.MarkPosition;
                return;
            }

            this.markAnchor.transform.position = Vector3.MoveTowards(
                this.markAnchor.transform.position,
                this.MarkPosition,
                this.aimSlideSpeed * deltaTime);
        }

        private void EndCameraFollow()
        {
            if (!this.cameraFollowing)
            {
                return;
            }

            this.cameraFollowing = false;
            this.camera?.Restore();
        }

        private void DestroyAnchor()
        {
            if (this.markAnchor == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(this.markAnchor);
            }
            else
            {
                DestroyImmediate(this.markAnchor);
            }

            this.markAnchor = null;
        }

        private static int ResolveFacingSign(AbilityContext context)
        {
            if (context?.Owner != null)
            {
                var facing = context.Owner.GetComponent<IAbilityFacing>()
                    ?? context.Owner.GetComponentInParent<IAbilityFacing>();
                if (facing != null)
                {
                    return facing.FacingSign >= 0 ? 1 : -1;
                }
            }

            return context != null && context.AimData.Direction.x < 0f ? -1 : 1;
        }

        private void ClampSerialized()
        {
            this.leapDuration = Mathf.Max(0f, this.leapDuration);
            this.leapHeight = Mathf.Max(0f, this.leapHeight);
            this.markLeadDistance = Mathf.Max(0f, this.markLeadDistance);
            this.aimDuration = Mathf.Max(0f, this.aimDuration);
            this.aimSlideSpeed = Mathf.Max(0f, this.aimSlideSpeed);
            this.plungeHeight = Mathf.Max(0f, this.plungeHeight);
            this.plungeStartSpeed = Mathf.Max(0.01f, this.plungeStartSpeed);
            this.plungeAccel = Mathf.Max(0.0001f, this.plungeAccel);
            this.impactRadius = Mathf.Max(0.05f, this.impactRadius);
            this.landHold = Mathf.Max(0f, this.landHold);
            this.arenaFallbackHalfWidth = Mathf.Max(0f, this.arenaFallbackHalfWidth);
            this.arenaEdgePadding = Mathf.Max(0f, this.arenaEdgePadding);
            this.wallProbeDistance = Mathf.Max(0.01f, this.wallProbeDistance);
            this.groundProbeDistance = Mathf.Max(0.01f, this.groundProbeDistance);
        }

        private void Awake()
        {
            this.ClampSerialized();
        }

        private void OnDisable()
        {
            if (this.Phase == SkyfallPhase.Idle && !this.invulnerabilityHeld && !this.lockHeld)
            {
                return;
            }

            this.Restore();
            this.Phase = SkyfallPhase.Idle;
            this.HasActiveMark = false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.ClampSerialized();
        }
#endif
    }
}
