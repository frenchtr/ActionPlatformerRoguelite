using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>PROTOTYPE queries for enemies, facing, and ground marks.</summary>
    public static class PrototypeAbilityWorld
    {
        public static bool IsDead(IHasHealth target)
        {
            if (target?.Health == null)
            {
                return true;
            }

            if (target.Health is Health health)
            {
                return health.IsDead;
            }

            return target.Health.Current.Value <= 0f;
        }

        public static int FacingSign(GameObject owner)
        {
            var facing = owner != null
                ? owner.GetComponent<IAbilityFacing>() ?? owner.GetComponentInParent<IAbilityFacing>()
                : null;
            return facing == null || facing.FacingSign >= 0 ? 1 : -1;
        }

        public static IHasHealth FindPlayerHealth(GameObject owner)
        {
            return owner != null
                ? owner.GetComponent<IHasHealth>() ?? owner.GetComponentInParent<IHasHealth>()
                : null;
        }

        public static List<IHasHealth> FindEnemies(GameObject owner)
        {
            var result = new List<IHasHealth>();
            var self = FindPlayerHealth(owner);
            var bodies = Object.FindObjectsByType<HealthBehaviour>(FindObjectsInactive.Exclude);
            for (var i = 0; i < bodies.Length; i++)
            {
                var body = bodies[i];
                if (body == null || IsDead(body))
                {
                    continue;
                }

                if (self != null && ReferenceEquals(body, self))
                {
                    continue;
                }

                if (owner != null && (body.transform == owner.transform || body.transform.IsChildOf(owner.transform)))
                {
                    continue;
                }

                result.Add(body);
            }

            return result;
        }

        public static List<IHasHealth> FindOnScreenEnemies(GameObject owner, float viewportMargin = 0f)
        {
            var all = FindEnemies(owner);
            var camera = Camera.main;
            if (camera == null)
            {
                return all;
            }

            var margin = Mathf.Max(0f, viewportMargin);
            var visible = new List<IHasHealth>();
            for (var i = 0; i < all.Count; i++)
            {
                var component = all[i] as Component;
                if (component == null)
                {
                    continue;
                }

                var view = camera.WorldToViewportPoint(component.transform.position);
                if (view.z > 0f
                    && view.x >= -margin
                    && view.x <= 1f + margin
                    && view.y >= -margin
                    && view.y <= 1f + margin)
                {
                    visible.Add(all[i]);
                }
            }

            return visible;
        }

        public static IHasHealth FindNearestOnScreenInFacing(GameObject owner, float viewportMargin)
        {
            if (owner == null)
            {
                return null;
            }

            var facing = FacingSign(owner);
            var origin = owner.transform.position;
            IHasHealth best = null;
            var bestDistance = float.MaxValue;
            var enemies = FindOnScreenEnemies(owner, viewportMargin);
            for (var i = 0; i < enemies.Count; i++)
            {
                var component = enemies[i] as Component;
                if (component == null)
                {
                    continue;
                }

                var deltaX = component.transform.position.x - origin.x;
                if (deltaX * facing < -0.05f)
                {
                    continue;
                }

                var distance = Mathf.Abs(deltaX);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemies[i];
                }
            }

            return best;
        }

        public static IHasHealth FindNearestInFacing(GameObject owner, float range)
        {
            if (owner == null)
            {
                return null;
            }

            var facing = FacingSign(owner);
            var origin = owner.transform.position;
            IHasHealth best = null;
            var bestDistance = range;
            var enemies = FindEnemies(owner);
            for (var i = 0; i < enemies.Count; i++)
            {
                var component = enemies[i] as Component;
                if (component == null)
                {
                    continue;
                }

                var deltaX = component.transform.position.x - origin.x;
                if (deltaX * facing < -0.05f)
                {
                    continue;
                }

                var distance = Mathf.Abs(deltaX);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = enemies[i];
                }
            }

            return best;
        }

        public static Vector3 GroundMarkAhead(GameObject owner, float distance)
        {
            var facing = FacingSign(owner);
            var origin = owner != null ? owner.transform.position : Vector3.zero;
            if (TryGroundAt(owner, origin.x + facing * distance, origin.z, origin.y, out var point))
            {
                return point;
            }

            return origin + new Vector3(facing * distance, 0f, 0f);
        }

        public static bool TryGroundAt(GameObject owner, float x, float z, float fallbackY, out Vector3 point)
        {
            var start = new Vector3(x, fallbackY + 16f, z);
            var hits = Physics.RaycastAll(start, Vector3.down, 32f, ~0, QueryTriggerInteraction.Ignore);
            var bestDelta = float.MaxValue;
            var found = false;
            point = new Vector3(x, fallbackY, z);
            for (var i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.normal.y < 0.5f)
                {
                    continue;
                }

                if (owner != null
                    && (hit.collider.transform == owner.transform
                        || hit.collider.transform.IsChildOf(owner.transform)))
                {
                    continue;
                }

                if (hit.collider.GetComponentInParent<IHasHealth>() != null)
                {
                    continue;
                }

                var delta = Mathf.Abs(hit.point.y - fallbackY);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    point = hit.point;
                    found = true;
                }
            }

            return found;
        }

        public static GameObject MakeMarker(string name, Vector3 position, Vector3 scale, Color color)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = name;
            marker.transform.position = position;
            marker.transform.localScale = scale;
            var collider = marker.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            var renderer = marker.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }

            return marker;
        }
    }
}
