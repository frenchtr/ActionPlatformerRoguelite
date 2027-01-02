using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Face-aimed shot. A partial draw drops as it flies and stops on the first enemy.
    /// A full draw stays level and pierces every enemy. Either shot stops on a wall.
    /// A miss despawns at the end of its lifetime.
    /// </summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        private static readonly Collider[] Hits = new Collider[16];
        private readonly List<IHasHealth> pierced = new();

        private Vector3 direction = Vector3.right;
        private Vector3 velocity = Vector3.right;
        private float speed;
        private float dropAcceleration;
        private float lifetime;
        private float damage;
        private Vector3 hitboxSize = new(0.4f, 0.4f, 0.6f);
        private LayerMask hitMask = ~0;
        private Transform owner;
        private IDamageSource source;
        private float shakeForce;
        private ISignalBus bus;
        private IAudioService audio;
        private SoundCue impactCue;
        private SoundCue surfaceCue;
        private float age;
        private bool despawned;
        private bool pierces;
        private float hitLead;
        private IDamageType damageType;

        public float Damage => this.damage;

        public IDamageType Type => this.damageType ?? DamageType.None;

        public bool Pierces => this.pierces;

        public IDamageSource Source => this.source;

        public static ArrowProjectile Spawn(ArrowLaunch launch)
        {
            var go = new GameObject("Arrow");
            var direction = launch.Direction.sqrMagnitude > 0.0001f
                ? launch.Direction.normalized
                : Vector3.right;
            go.transform.position = launch.Origin;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            var nocked = false;
            if (launch.Visual != null)
            {
                nocked = MountVisual(go.transform, launch.Visual);
            }
            else
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "ArrowMesh";
                cube.transform.SetParent(go.transform, false);
                cube.transform.localScale = new Vector3(0.12f, 0.12f, 0.55f);
                var collider = cube.GetComponent<Collider>();
                if (collider != null)
                {
                    DestroyObject(collider);
                }

                Tint(cube, new Color(0.86f, 0.74f, 0.38f));
            }

            var arrow = go.AddComponent<ArrowProjectile>();
            arrow.direction = direction;
            arrow.speed = Mathf.Max(0f, launch.Speed);
            arrow.dropAcceleration = Mathf.Max(0f, launch.DropAcceleration);
            arrow.velocity = direction * arrow.speed;
            arrow.lifetime = Mathf.Max(0f, launch.Lifetime);
            arrow.damage = Mathf.Max(0f, launch.Damage);
            arrow.hitboxSize = launch.HitboxSize;
            arrow.hitMask = launch.HitMask;
            arrow.owner = launch.Owner;
            arrow.source = launch.Source;
            arrow.shakeForce = Mathf.Max(0f, launch.ShakeForce);
            arrow.bus = launch.Bus;
            arrow.audio = launch.Audio;
            arrow.impactCue = launch.ImpactCue;
            arrow.surfaceCue = launch.SurfaceCue;
            arrow.pierces = launch.Pierces;
            arrow.damageType = launch.DamageType;
            arrow.hitLead = nocked ? ShaftLength * 0.5f : 0f;
            return arrow;
        }

        public void Tick(float deltaTime)
        {
            if (this.despawned)
            {
                return;
            }

            var step = Mathf.Max(0f, deltaTime);
            this.age += step;
            this.velocity += Vector3.down * this.dropAcceleration * step;
            if (this.velocity.sqrMagnitude > 0.0001f)
            {
                this.direction = this.velocity.normalized;
                var up = Mathf.Abs(this.direction.y) > 0.99f ? Vector3.forward : Vector3.up;
                this.transform.rotation = Quaternion.LookRotation(this.direction, up);
            }

            var distance = this.velocity.magnitude * step;
            var span = Mathf.Max(0.05f, Mathf.Max(this.hitboxSize.x, this.hitboxSize.z));
            var steps = Mathf.Max(1, Mathf.CeilToInt(distance / span));
            var slice = distance / steps;
            for (var i = 0; i < steps; i++)
            {
                this.transform.position += this.direction * slice;
                if (this.TryHit())
                {
                    this.Despawn();
                    return;
                }
            }

            if (this.age >= this.lifetime)
            {
                this.Despawn();
            }
        }

        private void Update()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }

        private bool TryHit()
        {
            var count = Physics.OverlapBoxNonAlloc(
                this.transform.position + (this.direction * this.hitLead),
                this.hitboxSize * 0.5f,
                Hits,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            IHasHealth closest = null;
            var closestAlong = float.PositiveInfinity;
            var blocked = false;
            var ownerRoot = this.owner != null ? this.owner.root : null;
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit == null)
                {
                    continue;
                }

                if (ownerRoot != null && hit.transform.root == ownerRoot)
                {
                    continue;
                }

                var health = hit.GetComponentInParent<IHasHealth>();
                if (health != null)
                {
                    if (this.AlreadyPierced(health))
                    {
                        continue;
                    }

                    if (health.Health != null && health.Health.Current.Value > 0f)
                    {
                        if (this.pierces)
                        {
                            this.ApplyDamage(health);
                            continue;
                        }

                        var along = Vector3.Dot(hit.bounds.center - this.transform.position, this.direction);
                        if (along < closestAlong)
                        {
                            closestAlong = along;
                            closest = health;
                        }

                        continue;
                    }
                }

                blocked = true;
            }

            if (!this.pierces && closest?.Health != null)
            {
                this.ApplyDamage(closest);
                return true;
            }

            if (blocked)
            {
                this.PlayCue(this.surfaceCue != null ? this.surfaceCue : this.impactCue);
            }

            return blocked;
        }

        private void ApplyDamage(IHasHealth target)
        {
            this.pierced.Add(target);
            var damage = this.damage;
            if (this.source is Component attacker)
            {
                var rules = attacker.GetComponent<BoonRulesBehaviour>();
                if (rules != null)
                {
                    damage = rules.ModifyWeaponHit(new WeaponHitQuery
                    {
                        Damage = damage,
                        IsArrow = true,
                        IsBehind = BackstabDamage.HitsBehind(this.source, target),
                        Charge = 1f,
                        Target = target,
                    });
                }
            }

            target.Health.TakeDamage(this.source, damage, this.Type);
            this.PublishShake(target);
            this.PlayCue(this.impactCue);
        }

        private bool AlreadyPierced(IHasHealth health)
        {
            for (var i = 0; i < this.pierced.Count; i++)
            {
                if (ReferenceEquals(this.pierced[i], health))
                {
                    return true;
                }
            }

            return false;
        }

        private void PlayCue(SoundCue cue)
        {
            if (cue == null)
            {
                return;
            }

            this.audio?.Play(cue);
        }

        private void PublishShake(IHasHealth target)
        {
            if (this.bus == null || this.shakeForce <= 0f || target == null)
            {
                return;
            }

            this.bus.Publish(new WeaponImpactShakeSignal
            {
                Source = this.source,
                Target = target,
                Force = this.shakeForce,
            });
        }

        private void Despawn()
        {
            if (this.despawned)
            {
                return;
            }

            this.despawned = true;
            DestroyObject(this.gameObject);
        }

        private static void Tint(GameObject go, Color color)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (renderer == null || shader == null)
            {
                return;
            }

            var material = new Material(shader) { color = color };
            renderer.sharedMaterial = material;
        }

        private static bool MountVisual(Transform root, GameObject prefab)
        {
            var visual = Object.Instantiate(prefab, root, false);
            visual.name = prefab.name;
            visual.transform.localScale = Vector3.one;
            var colliders = visual.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                DestroyObject(colliders[i]);
            }

            return AimShaftAlongForward(visual.transform);
        }

        private const float ShaftLength = 0.7f;

        /// <summary>
        /// The Archer mesh is a long ribbon and is not modeled along forward. Fit it to
        /// a nocked arrow, point the narrow head forward, and park the fletching on the projectile.
        /// </summary>
        private static bool AimShaftAlongForward(Transform visual)
        {
            var points = new List<Vector3>(64);
            CollectLocalPoints(visual, points);
            if (!TryShaftEnds(points, out var head, out var tail))
            {
                return false;
            }

            var shaft = head - tail;
            var length = shaft.magnitude;
            if (length < 0.0001f)
            {
                return false;
            }

            var fit = ShaftLength / length;
            var aim = Quaternion.FromToRotation(shaft, Vector3.forward);
            visual.localScale = Vector3.one * fit;
            visual.localRotation = aim;
            visual.localPosition = -(aim * (tail * fit));
            return true;
        }

        private static void CollectLocalPoints(Transform visual, List<Vector3> points)
        {
            var filters = visual.GetComponentsInChildren<MeshFilter>(true);
            for (var i = 0; i < filters.Length; i++)
            {
                AddMeshPoints(points, visual, filters[i].sharedMesh, filters[i].transform);
            }

            var skinned = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var i = 0; i < skinned.Length; i++)
            {
                var renderer = skinned[i];
                if (renderer.sharedMesh == null)
                {
                    continue;
                }

                var baked = new Mesh();
                renderer.BakeMesh(baked);
                AddMeshPoints(points, visual, baked, renderer.transform);
                DestroyObject(baked);
            }
        }

        private static void AddMeshPoints(List<Vector3> points, Transform visual, Mesh mesh, Transform space)
        {
            if (mesh == null)
            {
                return;
            }

            var vertices = mesh.vertices;
            for (var i = 0; i < vertices.Length; i++)
            {
                points.Add(visual.InverseTransformPoint(space.TransformPoint(vertices[i])));
            }
        }

        private static bool TryShaftEnds(List<Vector3> points, out Vector3 head, out Vector3 tail)
        {
            head = default;
            tail = default;
            if (points == null || points.Count < 2)
            {
                return false;
            }

            var best = 0f;
            var endA = points[0];
            var endB = points[0];
            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    var sqr = (points[j] - points[i]).sqrMagnitude;
                    if (sqr <= best)
                    {
                        continue;
                    }

                    best = sqr;
                    endA = points[i];
                    endB = points[j];
                }
            }

            if (best < 0.0001f)
            {
                return false;
            }

            var length = Mathf.Sqrt(best);
            var spreadA = EndSpread(points, endA, endB - endA, length);
            var spreadB = EndSpread(points, endB, endA - endB, length);
            if (spreadA <= spreadB)
            {
                head = endA;
                tail = endB;
            }
            else
            {
                head = endB;
                tail = endA;
            }

            return true;
        }

        private static float EndSpread(List<Vector3> points, Vector3 end, Vector3 axis, float length)
        {
            var limit = Mathf.Max(length * 0.25f, 0.0001f);
            var axisUnit = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.forward;
            var sum = 0f;
            var count = 0;
            for (var i = 0; i < points.Count; i++)
            {
                var offset = points[i] - end;
                if (Mathf.Abs(Vector3.Dot(offset, axisUnit)) > limit)
                {
                    continue;
                }

                sum += Vector3.Cross(offset, axisUnit).magnitude;
                count++;
            }

            return count == 0 ? 0f : sum / count;
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }

    public struct ArrowLaunch
    {
        public Vector3 Origin;
        public Vector3 Direction;
        public float Speed;
        public float DropAcceleration;
        public float Lifetime;
        public float Damage;
        public Vector3 HitboxSize;
        public LayerMask HitMask;
        public Transform Owner;
        public IDamageSource Source;
        public IDamageType DamageType;
        public float ShakeForce;
        public ISignalBus Bus;
        public IAudioService Audio;
        public SoundCue ImpactCue;
        public SoundCue SurfaceCue;
        public GameObject Visual;
        public bool Pierces;
    }
}
