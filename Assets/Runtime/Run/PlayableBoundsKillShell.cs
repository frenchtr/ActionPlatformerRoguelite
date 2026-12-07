using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Six kill slabs that follow the loaded level modules. Anything with health
    /// that leaves the playable bounds — a missed gate, a fall, a shove out of
    /// the arena — dies. The shell resizes as rooms stream in and out.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayableBoundsKillShell : MonoBehaviour
    {
        public const float OutsideMargin = 4f;
        public const float BelowMargin = 4f;
        public const float AboveMargin = 16f;
        public const float Thickness = 4f;

        /// <summary>Branch candidates are parked far below the play plane.</summary>
        private const float ParkedModuleCutoffY = -40f;

        private KillPlane below;
        private KillPlane above;
        private KillPlane west;
        private KillPlane east;
        private KillPlane north;
        private KillPlane south;

        public readonly struct Face
        {
            public Face(Vector3 center, Vector3 size)
            {
                this.Center = center;
                this.Size = size;
            }

            public Vector3 Center { get; }

            public Vector3 Size { get; }

            public bool Contains(Vector3 point)
            {
                var half = this.Size * 0.5f;
                var min = this.Center - half;
                var max = this.Center + half;
                return point.x >= min.x && point.x <= max.x
                    && point.y >= min.y && point.y <= max.y
                    && point.z >= min.z && point.z <= max.z;
            }
        }

        public static PlayableBoundsKillShell EnsureExists(Transform parent)
        {
            if (parent != null)
            {
                var existing = parent.GetComponentInChildren<PlayableBoundsKillShell>(true);
                if (existing != null)
                {
                    existing.gameObject.SetActive(true);
                    return existing;
                }
            }

            var host = new GameObject(nameof(PlayableBoundsKillShell));
            if (parent != null)
            {
                host.transform.SetParent(parent, false);
            }

            return host.AddComponent<PlayableBoundsKillShell>();
        }

        public static void ComputeFaces(
            Bounds playable,
            out Face below,
            out Face above,
            out Face west,
            out Face east,
            out Face north,
            out Face south)
        {
            var min = playable.min;
            var max = playable.max;
            var x0 = min.x - OutsideMargin;
            var x1 = max.x + OutsideMargin;
            var z0 = min.z - OutsideMargin;
            var z1 = max.z + OutsideMargin;
            var y0 = min.y - BelowMargin;
            var y1 = max.y + AboveMargin;
            var thick = Thickness;

            var spanX = (x1 - x0) + (thick * 2f);
            var spanY = (y1 - y0) + (thick * 2f);
            var spanZ = (z1 - z0) + (thick * 2f);
            var midX = (x0 + x1) * 0.5f;
            var midY = (y0 + y1) * 0.5f;
            var midZ = (z0 + z1) * 0.5f;

            below = new Face(new Vector3(midX, y0 - (thick * 0.5f), midZ), new Vector3(spanX, thick, spanZ));
            above = new Face(new Vector3(midX, y1 + (thick * 0.5f), midZ), new Vector3(spanX, thick, spanZ));
            west = new Face(new Vector3(x0 - (thick * 0.5f), midY, midZ), new Vector3(thick, spanY, spanZ));
            east = new Face(new Vector3(x1 + (thick * 0.5f), midY, midZ), new Vector3(thick, spanY, spanZ));
            south = new Face(new Vector3(midX, midY, z0 - (thick * 0.5f)), new Vector3(spanX, spanY, thick));
            north = new Face(new Vector3(midX, midY, z1 + (thick * 0.5f)), new Vector3(spanX, spanY, thick));
        }

        private void Awake()
        {
            this.below = this.CreateFace("Below");
            this.above = this.CreateFace("Above");
            this.west = this.CreateFace("West");
            this.east = this.CreateFace("East");
            this.north = this.CreateFace("North");
            this.south = this.CreateFace("South");
        }

        private void FixedUpdate()
        {
            if (!TryGetPlayableBounds(out var playable))
            {
                this.SetFacesActive(false);
                return;
            }

            ComputeFaces(playable, out var belowFace, out var aboveFace, out var westFace, out var eastFace, out var northFace, out var southFace);
            this.Apply(this.below, belowFace);
            this.Apply(this.above, aboveFace);
            this.Apply(this.west, westFace);
            this.Apply(this.east, eastFace);
            this.Apply(this.north, northFace);
            this.Apply(this.south, southFace);
            this.SetFacesActive(true);
        }

        private KillPlane CreateFace(string name)
        {
            var face = new GameObject(name);
            face.transform.SetParent(this.transform, false);
            var box = face.AddComponent<BoxCollider>();
            box.isTrigger = true;
            var plane = face.AddComponent<KillPlane>();
            face.SetActive(false);
            return plane;
        }

        private void Apply(KillPlane plane, Face face)
        {
            if (plane == null)
            {
                return;
            }

            plane.transform.SetPositionAndRotation(face.Center, Quaternion.identity);
            if (plane.TryGetComponent<BoxCollider>(out var box))
            {
                box.center = Vector3.zero;
                box.size = WorldSizeToLocal(face.Size, plane.transform.lossyScale);
                box.isTrigger = true;
            }
        }

        private static Vector3 WorldSizeToLocal(Vector3 worldSize, Vector3 lossyScale)
        {
            return new Vector3(
                ScaleAxis(worldSize.x, lossyScale.x),
                ScaleAxis(worldSize.y, lossyScale.y),
                ScaleAxis(worldSize.z, lossyScale.z));
        }

        private static float ScaleAxis(float world, float lossy)
        {
            return Mathf.Abs(lossy) < 0.0001f ? world : world / lossy;
        }

        private void SetFacesActive(bool active)
        {
            this.SetActive(this.below, active);
            this.SetActive(this.above, active);
            this.SetActive(this.west, active);
            this.SetActive(this.east, active);
            this.SetActive(this.north, active);
            this.SetActive(this.south, active);
        }

        private void SetActive(KillPlane plane, bool active)
        {
            if (plane != null && plane.gameObject.activeSelf != active)
            {
                plane.gameObject.SetActive(active);
            }
        }

        private static bool TryGetPlayableBounds(out Bounds bounds)
        {
            bounds = default;
            var modules = Object.FindObjectsByType<LevelModule>(FindObjectsSortMode.None);
            var has = false;
            for (var i = 0; i < modules.Length; i++)
            {
                EncapsulateModule(modules[i], ref bounds, ref has);
            }

            return has;
        }

        private static void EncapsulateModule(LevelModule module, ref Bounds bounds, ref bool has)
        {
            if (module == null || module.transform.position.y < ParkedModuleCutoffY)
            {
                return;
            }

            var found = false;
            var local = new Bounds();
            var colliders = module.GetComponentsInChildren<Collider>();
            for (var i = 0; i < colliders.Length; i++)
            {
                var collider = colliders[i];
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }

                if (!found)
                {
                    local = collider.bounds;
                    found = true;
                }
                else
                {
                    local.Encapsulate(collider.bounds);
                }
            }

            if (!found)
            {
                var renderers = module.GetComponentsInChildren<Renderer>();
                for (var i = 0; i < renderers.Length; i++)
                {
                    var renderer = renderers[i];
                    if (renderer == null || !renderer.enabled)
                    {
                        continue;
                    }

                    if (!found)
                    {
                        local = renderer.bounds;
                        found = true;
                    }
                    else
                    {
                        local.Encapsulate(renderer.bounds);
                    }
                }
            }

            if (!found)
            {
                return;
            }

            if (!has)
            {
                bounds = local;
                has = true;
                return;
            }

            bounds.Encapsulate(local);
        }
    }
}
