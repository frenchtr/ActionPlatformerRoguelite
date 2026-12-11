using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Face-aimed shot. Travels in a straight line, damages the first other health target, and stops on a wall.
    /// </summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        private static readonly Collider[] Hits = new Collider[16];

        private Vector3 direction = Vector3.right;
        private float speed;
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

        public float Damage => this.damage;

        public static ArrowProjectile Spawn(ArrowLaunch launch)
        {
            var go = new GameObject("Arrow");
            var direction = launch.Direction.sqrMagnitude > 0.0001f
                ? launch.Direction.normalized
                : Vector3.right;
            go.transform.position = launch.Origin;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            if (launch.Visual != null)
            {
                MountVisual(go.transform, launch.Visual);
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
            var distance = this.speed * step;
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
            this.Tick(Time.deltaTime);
        }

        private bool TryHit()
        {
            var count = Physics.OverlapBoxNonAlloc(
                this.transform.position,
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
                if (health?.Health != null && health.Health.Current.Value > 0f)
                {
                    var along = Vector3.Dot(hit.bounds.center - this.transform.position, this.direction);
                    if (along < closestAlong)
                    {
                        closestAlong = along;
                        closest = health;
                    }

                    continue;
                }

                blocked = true;
            }

            if (closest?.Health == null)
            {
                if (blocked)
                {
                    this.PlayCue(this.surfaceCue != null ? this.surfaceCue : this.impactCue);
                }

                return blocked;
            }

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
                        IsBehind = BackstabDamage.HitsBehind(this.source, closest),
                        Charge = 1f,
                        Target = closest,
                    });
                }
            }

            closest.Health.TakeDamage(this.source, damage, null);
            this.PublishShake(closest);
            this.PlayCue(this.impactCue);
            return true;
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

        private static void MountVisual(Transform root, GameObject prefab)
        {
            var visual = Object.Instantiate(prefab, root, false);
            visual.name = prefab.name;
            // The shaft runs along mesh -X. Yaw it onto flight forward and center the bounds on the hit.
            visual.transform.localPosition = new Vector3(-0.04f, -0.04f, -0.91f);
            visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            visual.transform.localScale = Vector3.one;
            var colliders = visual.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                DestroyObject(colliders[i]);
            }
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
        public float Lifetime;
        public float Damage;
        public Vector3 HitboxSize;
        public LayerMask HitMask;
        public Transform Owner;
        public IDamageSource Source;
        public float ShakeForce;
        public ISignalBus Bus;
        public IAudioService Audio;
        public SoundCue ImpactCue;
        public SoundCue SurfaceCue;
        public GameObject Visual;
    }
}
