using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE Holy Weapon look: held props tint gold, a light sits on the weapon,
    /// and gold particles cling to the weapon while Smite is stacked.
    /// </summary>
    public sealed class PrototypeSmiteGlow : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private readonly List<Renderer> tinted = new();
        private readonly List<Material[]> original = new();
        private readonly List<Material> created = new();
        private Light holyLight;
        private ParticleSystem weaponGlow;
        private ParticleSystem castBurst;
        private Material particleMaterial;
        private Transform weaponAnchor;
        private int appliedStacks = -1;

        public void Refresh(GameObject owner, int stacks)
        {
            if (owner == null || stacks <= 0)
            {
                this.Clear();
                return;
            }

            var weapon = FindWeapon(owner);
            if (stacks != this.appliedStacks || this.tinted.Count == 0 || this.weaponAnchor != weapon)
            {
                this.ApplyTint(owner, stacks);
                this.weaponAnchor = weapon;
            }

            this.EnsureLight(weapon, stacks);
            this.EnsureWeaponGlow(weapon, stacks);
        }

        public void Clear()
        {
            for (var i = 0; i < this.tinted.Count; i++)
            {
                if (this.tinted[i] != null && this.original[i] != null)
                {
                    this.tinted[i].sharedMaterials = this.original[i];
                }
            }

            this.tinted.Clear();
            this.original.Clear();
            for (var i = 0; i < this.created.Count; i++)
            {
                if (this.created[i] != null)
                {
                    Destroy(this.created[i]);
                }
            }

            this.created.Clear();
            this.appliedStacks = -1;
            this.weaponAnchor = null;
            if (this.holyLight != null)
            {
                this.holyLight.enabled = false;
            }

            if (this.weaponGlow != null)
            {
                this.weaponGlow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDestroy()
        {
            this.Clear();
            if (this.holyLight != null)
            {
                Destroy(this.holyLight.gameObject);
            }

            if (this.weaponGlow != null)
            {
                Destroy(this.weaponGlow.gameObject);
            }

            if (this.castBurst != null)
            {
                Destroy(this.castBurst.gameObject);
            }

            if (this.particleMaterial != null)
            {
                Destroy(this.particleMaterial);
            }
        }

        public static void PulseInfuse(GameObject owner, int stacks)
        {
            if (owner == null)
            {
                return;
            }

            var glow = owner.GetComponent<PrototypeSmiteGlow>()
                ?? FindAnyObjectByType<PrototypeSmiteGlow>();
            glow?.PlayCastBurst(FindWeapon(owner), stacks);
        }

        public static void PlayHitSpark(Vector3 center, int stacks)
        {
            var host = new GameObject("PROTOTYPE Smite Hit Spark");
            host.transform.position = center;
            var particles = host.AddComponent<ParticleSystem>();
            ConfigureSpark(particles, stacks, looping: false);
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = CreateParticleMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            particles.Play();
            Destroy(host, 0.7f);
        }

        private void PlayCastBurst(Transform weapon, int stacks)
        {
            if (weapon == null)
            {
                return;
            }

            if (this.castBurst == null)
            {
                var host = new GameObject("PROTOTYPE Smite Cast Burst");
                this.castBurst = host.AddComponent<ParticleSystem>();
                ConfigureSpark(this.castBurst, stacks, looping: false);
                var renderer = host.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = this.ParticleMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            this.castBurst.transform.SetParent(weapon, false);
            this.castBurst.transform.localPosition = Vector3.zero;
            ConfigureSpark(this.castBurst, stacks, looping: false);
            this.castBurst.Play();
        }

        private void ApplyTint(GameObject owner, int stacks)
        {
            this.Clear();
            var glow = Color.Lerp(
                new Color(1f, 0.86f, 0.35f, 1f),
                new Color(1f, 0.98f, 0.75f, 1f),
                Mathf.Clamp01((stacks - 1) / 4f));
            var slots = owner.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    continue;
                }

                var renderers = slots[i].GetComponentsInChildren<Renderer>(true);
                for (var r = 0; r < renderers.Length; r++)
                {
                    this.TintRenderer(renderers[r], glow, stacks);
                }
            }

            this.appliedStacks = stacks;
        }

        private void TintRenderer(Renderer renderer, Color glow, int stacks)
        {
            if (renderer == null || renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
            {
                return;
            }

            this.tinted.Add(renderer);
            this.original.Add(renderer.sharedMaterials);
            var source = renderer.sharedMaterials;
            var next = new Material[Mathf.Max(1, source.Length)];
            for (var i = 0; i < next.Length; i++)
            {
                var material = source.Length > i && source[i] != null
                    ? new Material(source[i])
                    : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                material.name = "PROTOTYPE Smite Glow";
                material.hideFlags = HideFlags.HideAndDontSave;
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, glow);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, glow);
                }

                if (material.HasProperty(EmissionId))
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor(EmissionId, glow * (1.4f + (0.35f * stacks)));
                }

                next[i] = material;
                this.created.Add(material);
            }

            renderer.sharedMaterials = next;
        }

        private void EnsureLight(Transform weapon, int stacks)
        {
            if (weapon == null)
            {
                return;
            }

            if (this.holyLight == null)
            {
                var host = new GameObject("PROTOTYPE Smite Light");
                this.holyLight = host.AddComponent<Light>();
                this.holyLight.type = LightType.Point;
                this.holyLight.shadows = LightShadows.None;
            }

            this.holyLight.transform.SetParent(weapon, false);
            this.holyLight.transform.localPosition = Vector3.zero;
            this.holyLight.enabled = true;
            this.holyLight.color = new Color(1f, 0.9f, 0.45f, 1f);
            this.holyLight.range = 1.6f + (0.25f * stacks);
            this.holyLight.intensity = 1.8f + (0.7f * stacks);
        }

        private void EnsureWeaponGlow(Transform weapon, int stacks)
        {
            if (weapon == null)
            {
                return;
            }

            if (this.weaponGlow == null)
            {
                var host = new GameObject("PROTOTYPE Smite Weapon Glow");
                this.weaponGlow = host.AddComponent<ParticleSystem>();
                var renderer = host.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = this.ParticleMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            this.weaponGlow.transform.SetParent(weapon, false);
            this.weaponGlow.transform.localPosition = Vector3.zero;
            ConfigureGlow(this.weaponGlow, stacks);
            if (!this.weaponGlow.isPlaying)
            {
                this.weaponGlow.Play();
            }
        }

        private Material ParticleMaterial()
        {
            if (this.particleMaterial == null)
            {
                this.particleMaterial = CreateParticleMaterial();
            }

            return this.particleMaterial;
        }

        private static void ConfigureGlow(ParticleSystem particles, int stacks)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = 0.55f + (0.05f * stacks);
            main.startSpeed = 0.18f + (0.04f * stacks);
            main.startSize = 0.11f + (0.02f * stacks);
            main.startColor = new Color(1f, 0.9f, 0.4f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.gravityModifier = -0.05f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = particles.emission;
            emission.rateOverTime = 18f + (6f * stacks);

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.16f;

            var color = particles.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f),
                    new GradientColorKey(new Color(1f, 0.78f, 0.25f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = gradient;
        }

        private static void ConfigureSpark(ParticleSystem particles, int stacks, bool looping)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = looping;
            main.playOnAwake = false;
            main.duration = 0.25f;
            main.startLifetime = 0.28f;
            main.startSpeed = 1.4f + (0.2f * stacks);
            main.startSize = 0.08f + (0.015f * stacks);
            main.startColor = new Color(1f, 0.94f, 0.55f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            main.gravityModifier = 0.15f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(10 + (3 * stacks))) });

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
        }

        private static Material CreateParticleMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            var material = new Material(shader)
            {
                name = "PROTOTYPE Smite Particles",
                hideFlags = HideFlags.HideAndDontSave,
            };
            var color = new Color(1f, 0.9f, 0.4f, 1f);
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, color);
            }

            material.color = color;
            return material;
        }

        private static Transform FindWeapon(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            var slots = owner.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    continue;
                }

                var renderers = slots[i].GetComponentsInChildren<Renderer>(true);
                for (var r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] is MeshRenderer || renderers[r] is SkinnedMeshRenderer)
                    {
                        return renderers[r].transform;
                    }
                }
            }

            return slots.Length > 0 && slots[0] != null ? slots[0].transform : owner.transform;
        }
    }
}
