using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Charge-gated chain of blink-strikes. At cast it takes the living on-screen foes,
    /// nearest-first from the cast origin. Each strike blinks the player to the far
    /// side of the next living foe on the XY play plane, turns facing toward that foe, and
    /// applies the Ability effects to that foe only. After the first pass it round-robins
    /// the same chain until the hit count is spent or no living foe remains. A kill during
    /// the chain grants a charge. When the chain ends the player returns to the cast
    /// position. The player holds i-frames and movement stays locked for the whole chain.
    /// </summary>
    public sealed class FlickeringWaltzDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private int strikeCount = 10;

        [SerializeField]
        private float strikeInterval = 0.15f;

        [SerializeField]
        private float sideOffset = 1.2f;

        [SerializeField]
        [Tooltip("Viewport margin that still counts as on-screen at each edge.")]
        private float onScreenEdgeMargin = 0.12f;

        [SerializeField]
        [Tooltip("Optional view camera. Empty uses Camera.main.")]
        private Camera viewCamera;

        private readonly List<EnemyTarget> chain = new();
        private readonly List<Vector3> strikePositions = new();
        private readonly List<string> struckTargetNames = new();

        private bool active;
        private bool completing;
        private bool holdingInvulnerability;
        private bool lockHeld;
        private Health invulnerabilityHealth;
        private CharacterMovementController movement;
        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;
        private int performedStrikes;
        private int activeStrikeCount;
        private int cursor;
        private int castFacingSign = 1;
        private float timer;
        private Vector3 castPosition;

        public int StrikeCount
        {
            get => this.strikeCount;
            set => this.strikeCount = Mathf.Max(1, value);
        }

        public float StrikeInterval
        {
            get => this.strikeInterval;
            set => this.strikeInterval = Mathf.Max(0f, value);
        }

        public float SideOffset
        {
            get => this.sideOffset;
            set => this.sideOffset = Mathf.Max(0f, value);
        }

        public float OnScreenEdgeMargin
        {
            get => this.onScreenEdgeMargin;
            set => this.onScreenEdgeMargin = Mathf.Max(0f, value);
        }

        public Camera ViewCamera
        {
            get => this.viewCamera;
            set => this.viewCamera = value;
        }

        public bool IsActive => this.active;

        public int PerformedStrikeCount => this.performedStrikes;

        public IReadOnlyList<Vector3> StrikePositions => this.strikePositions;

        public IReadOnlyList<string> StruckTargetNames => this.struckTargetNames;

        public Vector3 CastPosition => this.castPosition;

        public Vector3 LastStrikePosition { get; private set; }

        public int LastBlinkFacingSign { get; private set; } = 1;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.Begin(context, applyEffects, onComplete);
            this.TakeInvulnerability();
            this.SetPlayerLocked(true);
            this.TryStrikeNext(applyEffects);

            if (this.strikeInterval <= 0f)
            {
                while (this.performedStrikes < this.activeStrikeCount && this.TryStrikeNext(this.applyEffects))
                {
                }

                this.Finish();
                return;
            }

            if (this.performedStrikes >= this.activeStrikeCount || !this.HasLivingTarget())
            {
                this.Finish();
                return;
            }

            this.timer = this.strikeInterval;
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.context = context ?? this.context;
            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            if (this.applyEffects == null)
            {
                return;
            }

            var dt = Mathf.Max(0f, deltaTime);
            this.timer -= dt;
            while (this.active && this.timer <= 0f && this.performedStrikes < this.activeStrikeCount)
            {
                if (!this.TryStrikeNext(this.applyEffects))
                {
                    this.Finish();
                    return;
                }

                if (this.performedStrikes >= this.activeStrikeCount || !this.HasLivingTarget())
                {
                    this.Finish();
                    return;
                }

                this.timer += this.strikeInterval > 0f ? this.strikeInterval : 0.0001f;
            }
        }

        public void Stop(AbilityContext context)
        {
            if (!this.active)
            {
                return;
            }

            this.context = context ?? this.context;
            this.Finish();
        }

        private void Begin(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.active = true;
            this.completing = false;
            this.performedStrikes = 0;
            this.cursor = 0;
            this.timer = 0f;
            this.chain.Clear();
            this.strikePositions.Clear();
            this.struckTargetNames.Clear();
            this.ClampSerialized();
            this.activeStrikeCount = this.ResolveStrikeCount(context?.Owner);

            var owner = context?.Owner;
            this.castPosition = owner != null ? owner.transform.position : Vector3.zero;
            this.movement = owner != null
                ? owner.GetComponent<CharacterMovementController>()
                    ?? owner.GetComponentInParent<CharacterMovementController>()
                : null;
            var direction = context != null ? context.AimData.Direction : Vector3.right;
            this.castFacingSign = direction.x < 0f
                ? -1
                : direction.x > 0f
                    ? 1
                    : this.ResolveFacingSign(owner);
            this.LastBlinkFacingSign = this.castFacingSign;
            this.LastStrikePosition = this.castPosition;
            this.BuildChain(owner);
        }

        private void BuildChain(GameObject owner)
        {
            this.chain.Clear();
            if (owner == null)
            {
                return;
            }

            var enemies = UnityEngine.Object.FindObjectsByType<EnemyDeath>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null)
                {
                    continue;
                }

                var health = enemy.GetComponent<HealthBehaviour>() ?? enemy.GetComponentInParent<HealthBehaviour>();
                if (health == null || health.Health == null || health.Health.IsDead)
                {
                    continue;
                }

                var enemyTransform = health.transform;
                if (enemyTransform == owner.transform || enemyTransform.IsChildOf(owner.transform))
                {
                    continue;
                }

                var position = enemyTransform.position;
                if (!this.IsOnScreen(position))
                {
                    continue;
                }

                var horizontalOffset = position.x - this.castPosition.x;
                this.chain.Add(new EnemyTarget(health, enemyTransform, horizontalOffset * horizontalOffset));
            }

            this.chain.Sort(CompareNearestFirst);
        }

        private bool TryStrikeNext(Action applyEffects)
        {
            var target = this.PickNextLiving();
            if (target == null)
            {
                return false;
            }

            var owner = this.context?.Owner;
            if (owner == null)
            {
                return false;
            }

            var current = owner.transform.position;
            var enemyPosition = target.Transform.position;
            var sideSign = enemyPosition.x > current.x
                ? 1
                : enemyPosition.x < current.x
                    ? -1
                    : this.castFacingSign;
            var destination = new Vector3(
                enemyPosition.x + (sideSign * this.sideOffset),
                this.castPosition.y,
                this.castPosition.z);
            this.TeleportOwner(owner, destination);

            var facingTowardEnemy = -sideSign;
            this.FaceOwner(owner, facingTowardEnemy);
            this.LastBlinkFacingSign = facingTowardEnemy;
            this.LastStrikePosition = destination;
            this.strikePositions.Add(destination);
            this.struckTargetNames.Add(target.Transform.name);
            this.performedStrikes++;
            var lastStrike = this.performedStrikes >= this.activeStrikeCount || !this.HasOtherLiving(target);
            var rules = owner.GetComponent<BoonRulesBehaviour>()
                ?? owner.GetComponentInParent<BoonRulesBehaviour>();
            rules?.State.NoteWaltzStrike(this.chain.Count, lastStrike);

            var ctx = this.context;
            if (ctx != null)
            {
                ctx.Targets.Clear();
                ctx.Targets.Add(target.Health);
            }

            this.ArmKillCredit(owner, target.Health);
            applyEffects?.Invoke();
            this.GetComponent<KillCreditWindow>()?.Tick(0f);
            return true;
        }

        private void ArmKillCredit(GameObject owner, IHasHealth target)
        {
            var window = KillCreditWindow.Ensure(this.gameObject);
            window?.Arm(owner, target, this.GrantChargeOnKill);
        }

        private void GrantChargeOnKill()
        {
            this.GetComponent<ChargeCost>()?.GrantCharge();
        }

        private EnemyTarget PickNextLiving()
        {
            if (this.chain.Count == 0)
            {
                return null;
            }

            for (var i = 0; i < this.chain.Count; i++)
            {
                var index = (this.cursor + i) % this.chain.Count;
                var candidate = this.chain[index];
                if (IsLiving(candidate))
                {
                    this.cursor = (index + 1) % this.chain.Count;
                    return candidate;
                }
            }

            return null;
        }

        private bool HasOtherLiving(EnemyTarget current)
        {
            for (var i = 0; i < this.chain.Count; i++)
            {
                if (!ReferenceEquals(this.chain[i], current) && IsLiving(this.chain[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasLivingTarget()
        {
            for (var i = 0; i < this.chain.Count; i++)
            {
                if (IsLiving(this.chain[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLiving(EnemyTarget target)
        {
            return target != null
                && target.Transform != null
                && target.Health != null
                && target.Health.Health != null
                && !target.Health.Health.IsDead;
        }

        private static int CompareNearestFirst(EnemyTarget a, EnemyTarget b)
        {
            var byDistance = a.DistanceSquared.CompareTo(b.DistanceSquared);
            if (byDistance != 0)
            {
                return byDistance;
            }

            var byName = string.CompareOrdinal(a.Transform.name, b.Transform.name);
            if (byName != 0)
            {
                return byName;
            }

            return a.Transform.position.x.CompareTo(b.Transform.position.x);
        }

        private bool IsOnScreen(Vector3 world)
        {
            var camera = this.viewCamera != null ? this.viewCamera : Camera.main;
            if (camera == null)
            {
                return true;
            }

            var viewport = camera.WorldToViewportPoint(world);
            var margin = this.onScreenEdgeMargin;
            return viewport.z > 0f
                && viewport.x >= -margin
                && viewport.x <= 1f + margin
                && viewport.y >= -margin
                && viewport.y <= 1f + margin;
        }

        private int ResolveFacingSign(GameObject owner)
        {
            if (owner == null)
            {
                return 1;
            }

            var facing = owner.GetComponent<IAbilityFacing>() ?? owner.GetComponentInParent<IAbilityFacing>();
            return facing == null || facing.FacingSign >= 0 ? 1 : -1;
        }

        private void TeleportOwner(GameObject owner, Vector3 destination)
        {
            if (owner == null)
            {
                return;
            }

            if (this.movement != null)
            {
                this.movement.TeleportTo(destination);
                return;
            }

            owner.transform.position = destination;
        }

        private void SetPlayerLocked(bool locked)
        {
            this.lockHeld = locked;
            if (this.movement == null)
            {
                return;
            }

            this.movement.MovementSuspended = locked;
        }

        private void FaceOwner(GameObject owner, int sign)
        {
            if (owner == null || sign == 0)
            {
                return;
            }

            var controller = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            controller?.SetFacingSign(sign);
        }

        private void TakeInvulnerability()
        {
            var owner = this.context?.Owner;
            if (owner == null)
            {
                return;
            }

            var behaviour = owner.GetComponent<HealthBehaviour>() ?? owner.GetComponentInParent<HealthBehaviour>();
            var health = behaviour != null ? behaviour.Health : null;
            if (health == null)
            {
                return;
            }

            health.AddInvulnerabilitySource();
            this.invulnerabilityHealth = health;
            this.holdingInvulnerability = true;
        }

        private void ReleaseInvulnerability()
        {
            if (!this.holdingInvulnerability)
            {
                return;
            }

            this.holdingInvulnerability = false;
            this.invulnerabilityHealth?.RemoveInvulnerabilitySource();
            this.invulnerabilityHealth = null;
        }

        private void Finish()
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.completing = true;
            this.active = false;
            var owner = this.context?.Owner;
            if (owner != null)
            {
                this.TeleportOwner(owner, this.castPosition);
                this.FaceOwner(owner, this.castFacingSign);
            }

            this.SetPlayerLocked(false);
            this.ReleaseInvulnerability();
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
            this.completing = false;
        }

        private int ResolveStrikeCount(GameObject owner)
        {
            var scaling = AbilityScaling.Find(this);
            if (scaling == null)
            {
                return this.strikeCount;
            }

            return scaling.ResolveCount(owner, this.strikeCount);
        }

        private void ClampSerialized()
        {
            this.strikeCount = Mathf.Max(1, this.strikeCount);
            this.strikeInterval = Mathf.Max(0f, this.strikeInterval);
            this.sideOffset = Mathf.Max(0f, this.sideOffset);
            this.onScreenEdgeMargin = Mathf.Max(0f, this.onScreenEdgeMargin);
        }

        private void Awake()
        {
            this.ClampSerialized();
        }

        private void OnDestroy()
        {
            if (this.lockHeld)
            {
                this.SetPlayerLocked(false);
            }

            this.ReleaseInvulnerability();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.ClampSerialized();
        }
#endif

        private sealed class EnemyTarget
        {
            public EnemyTarget(HealthBehaviour health, Transform transform, float distanceSquared)
            {
                this.Health = health;
                this.Transform = transform;
                this.DistanceSquared = distanceSquared;
            }

            public HealthBehaviour Health { get; }

            public Transform Transform { get; }

            public float DistanceSquared { get; }
        }
    }
}
