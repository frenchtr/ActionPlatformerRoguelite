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

        public static List<IHasHealth> FindOnScreenEnemies(GameObject owner)
        {
            var all = FindEnemies(owner);
            var camera = Camera.main;
            if (camera == null)
            {
                return all;
            }

            var visible = new List<IHasHealth>();
            for (var i = 0; i < all.Count; i++)
            {
                var component = all[i] as Component;
                if (component == null)
                {
                    continue;
                }

                var view = camera.WorldToViewportPoint(component.transform.position);
                if (view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f)
                {
                    visible.Add(all[i]);
                }
            }

            return visible;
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
            var start = owner.transform.position + new Vector3(facing * distance, 2.5f, 0f);
            if (Physics.Raycast(start, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point;
            }

            return owner.transform.position + new Vector3(facing * distance, 0f, 0f);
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
