using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Spawns a line of fixed hitboxes along the facing locked at cast.
    /// At most <see cref="MaxActive"/> boxes stay live. The line stops when the
    /// next box would overlap solid geometry that is not a damageable body.
    /// </summary>
    public sealed class RollingThunderDelivery : MonoBehaviour, IAbilityDelivery
    {
        private const int MinActive = 3;
        private const int MaxActiveCap = 5;

        private static readonly Collider[] OverlapBuffer = new Collider[32];
        private static readonly RaycastHit[] CastBuffer = new RaycastHit[32];

        [SerializeField]
        [Tooltip("Wider than Step so each box overlaps the previous one. Step is still how far the line advances per box.")]
        private Vector3 segmentSize = new(2.5f, 1.6f, 1.2f);

        [SerializeField]
        private float step = 2f;

        [SerializeField]
        private int maxActive = 4;

        [SerializeField]
        private float spawnInterval = 0.08f;

        [SerializeField]
        private int maxSegments = 24;

        [SerializeField]
        private float blockerHalfHeight = 0.35f;

        [SerializeField]
        private LayerMask blockerMask = ~0;

        private readonly List<LiveSegment> live = new(MaxActiveCap);
        private readonly List<Vector3> spawnedCenters = new(24);

        private bool active;
        private bool completing;
        private bool spawningStopped;
        private float spawnTimer;
        private Vector3 lockedOrigin;
        private Vector3 lockedDirection;
        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;

        public bool HasCurrentSegment { get; private set; }

        public bool CurrentSegmentJustSpawned { get; private set; }

        public Vector3 CurrentCenter { get; private set; }

        public Vector3 CurrentSize => this.segmentSize;

        public int ActiveCount => this.live.Count;

        public int SpawnedCount => this.spawnedCenters.Count;

        public IReadOnlyList<Vector3> SpawnedCenters => this.spawnedCenters;

        public Vector3 SegmentSize
        {
            get => this.segmentSize;
            set
            {
                value.x = Mathf.Max(0.05f, value.x);
                value.y = Mathf.Max(0.05f, value.y);
                value.z = Mathf.Max(0.05f, value.z);
                this.segmentSize = value;
            }
        }

        public float Step
        {
            get => this.step;
            set => this.step = Mathf.Max(0.05f, value);
        }

        public int MaxActive
        {
            get => this.maxActive;
            set => this.maxActive = ClampActive(value);
        }

        public float SpawnInterval
        {
            get => this.spawnInterval;
            set => this.spawnInterval = Mathf.Max(0f, value);
        }

        /// <summary>How long a box stays live. Spawn cadence times the live cap.</summary>
        public float SegmentLifetime =>
            this.spawnInterval <= 0f ? 0f : this.spawnInterval * this.maxActive;

        public int MaxSegments
        {
            get => this.maxSegments;
            set => this.maxSegments = Mathf.Max(1, value);
        }

        public float BlockerHalfHeight
        {
            get => this.blockerHalfHeight;
            set => this.blockerHalfHeight = Mathf.Max(0.05f, value);
        }

        public LayerMask BlockerMask
        {
            get => this.blockerMask;
            set => this.blockerMask = value;
        }

        public Vector3 GetLiveCenter(int index)
        {
            return this.live[index].Center;
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.Begin(context, applyEffects, onComplete);
            if (this.spawnInterval <= 0f)
            {
                while (this.TrySpawnNext())
                {
                }

                this.Finish();
                return;
            }

            if (!this.TrySpawnNext() && this.live.Count == 0)
            {
                this.Finish();
            }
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
            if (this.spawnInterval <= 0f)
            {
                this.Finish();
                return;
            }

            var dt = Mathf.Max(0f, deltaTime);
            for (var i = this.live.Count - 1; i >= 0; i--)
            {
                this.live[i].Remaining -= dt;
                if (this.live[i].Remaining <= 0f)
                {
                    this.live.RemoveAt(i);
                }
            }

            for (var i = 0; i < this.live.Count; i++)
            {
                this.ApplySegment(this.live[i], justSpawned: false);
            }

            if (!this.spawningStopped)
            {
                this.spawnTimer += dt;
                while (!this.spawningStopped && this.spawnTimer >= this.spawnInterval)
                {
                    this.spawnTimer -= this.spawnInterval;
                    this.TrySpawnNext();
                }
            }

            if (this.spawningStopped && this.live.Count == 0)
            {
                this.Finish();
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
            this.spawningStopped = false;
            this.spawnTimer = 0f;
            this.live.Clear();
            this.spawnedCenters.Clear();
            this.HasCurrentSegment = false;
            this.CurrentSegmentJustSpawned = false;
            this.ClampSerialized();

            var direction = context != null ? context.AimData.Direction : Vector3.right;
            this.lockedDirection = direction.x < 0f ? Vector3.left : Vector3.right;
            this.lockedOrigin = context != null ? context.AimData.Origin : Vector3.zero;
        }

        private bool TrySpawnNext()
        {
            if (!this.active || this.spawningStopped)
            {
                return false;
            }

            if (this.spawnedCenters.Count >= this.maxSegments)
            {
                this.spawningStopped = true;
                return false;
            }

            var index = this.spawnedCenters.Count;
            var center = this.CenterForIndex(index);
            if (this.IsBlocked(center, index))
            {
                this.spawningStopped = true;
                return false;
            }

            while (this.live.Count >= this.maxActive)
            {
                this.live.RemoveAt(0);
            }

            var segment = new LiveSegment
            {
                Center = center,
                Remaining = this.SegmentLifetime,
            };
            this.live.Add(segment);
            this.spawnedCenters.Add(center);
            this.ApplySegment(segment, justSpawned: true);
            return true;
        }

        private Vector3 CenterForIndex(int index)
        {
            var along = (index + 0.5f) * this.step;
            return this.lockedOrigin + (this.lockedDirection * along);
        }

        private bool IsBlocked(Vector3 prospectiveCenter, int index)
        {
            var owner = this.context != null ? this.context.Owner : null;
            var half = new Vector3(
                this.segmentSize.x * 0.5f,
                this.blockerHalfHeight,
                this.segmentSize.z * 0.5f);
            var overlapCount = Physics.OverlapBoxNonAlloc(
                prospectiveCenter,
                half,
                OverlapBuffer,
                Quaternion.identity,
                this.blockerMask,
                QueryTriggerInteraction.Ignore);
            for (var i = 0; i < overlapCount; i++)
            {
                var collider = OverlapBuffer[i];
                OverlapBuffer[i] = null;
                if (IsEnvironmentBlocker(collider, owner))
                {
                    return true;
                }
            }

            var from = index == 0 ? this.lockedOrigin : this.spawnedCenters[index - 1];
            var hitCount = Physics.BoxCastNonAlloc(
                from,
                half,
                this.lockedDirection,
                CastBuffer,
                Quaternion.identity,
                this.step,
                this.blockerMask,
                QueryTriggerInteraction.Ignore);
            for (var i = 0; i < hitCount; i++)
            {
                var hit = CastBuffer[i];
                if (!IsEnvironmentBlocker(hit.collider, owner) || !this.IsInFront(hit.collider, from))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private bool IsInFront(Collider collider, Vector3 from)
        {
            var bounds = collider.bounds;
            if (this.lockedDirection.x >= 0f)
            {
                return bounds.max.x >= from.x - 0.01f;
            }

            return bounds.min.x <= from.x + 0.01f;
        }

        private static bool IsEnvironmentBlocker(Collider collider, GameObject owner)
        {
            if (collider == null || !collider.enabled || collider.isTrigger)
            {
                return false;
            }

            if (owner != null)
            {
                var transform = collider.transform;
                if (transform == owner.transform || transform.IsChildOf(owner.transform))
                {
                    return false;
                }
            }

            return collider.GetComponentInParent<IHasHealth>() == null;
        }

        private void ApplySegment(LiveSegment segment, bool justSpawned)
        {
            this.HasCurrentSegment = true;
            this.CurrentCenter = segment.Center;
            this.CurrentSegmentJustSpawned = justSpawned;
            this.context?.Ability?.ResolveTargets(this.context);

            var targets = this.context?.Targets;
            if (targets != null)
            {
                for (var i = targets.Count - 1; i >= 0; i--)
                {
                    var target = targets[i];
                    if (target == null || !segment.Hit.Add(target))
                    {
                        targets.RemoveAt(i);
                    }
                }
            }

            if (!justSpawned && (targets == null || targets.Count == 0))
            {
                return;
            }

            this.applyEffects?.Invoke();
        }

        private void Finish()
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.completing = true;
            this.active = false;
            this.spawningStopped = true;
            this.live.Clear();
            this.HasCurrentSegment = false;
            this.CurrentSegmentJustSpawned = false;
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
            this.completing = false;
        }

        private void ClampSerialized()
        {
            this.maxActive = ClampActive(this.maxActive);
            this.maxSegments = Mathf.Max(1, this.maxSegments);
            this.step = Mathf.Max(0.05f, this.step);
            this.spawnInterval = Mathf.Max(0f, this.spawnInterval);
            this.blockerHalfHeight = Mathf.Max(0.05f, this.blockerHalfHeight);
            this.segmentSize.x = Mathf.Max(0.05f, this.segmentSize.x);
            this.segmentSize.y = Mathf.Max(0.05f, this.segmentSize.y);
            this.segmentSize.z = Mathf.Max(0.05f, this.segmentSize.z);
        }

        private static int ClampActive(int value)
        {
            return Mathf.Clamp(value, MinActive, MaxActiveCap);
        }

        private void Awake()
        {
            this.ClampSerialized();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.ClampSerialized();
        }
#endif

        private sealed class LiveSegment
        {
            public Vector3 Center;
            public float Remaining;
            public readonly HashSet<IHasHealth> Hit = new();
        }
    }
}
