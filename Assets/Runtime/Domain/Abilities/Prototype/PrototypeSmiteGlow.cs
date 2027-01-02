using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE Holy Weapon look: held props tint gold and a light grows with stacks.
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
        private GameObject halo;
        private Material haloMaterial;
        private int appliedStacks = -1;

        public void Refresh(GameObject owner, int stacks)
        {
            if (owner == null)
            {
                this.Clear();
                return;
            }

            if (stacks <= 0)
            {
                this.Clear();
                return;
            }

            if (stacks != this.appliedStacks || this.tinted.Count == 0)
            {
                this.ApplyTint(owner, stacks);
            }

            this.EnsureLight(owner, stacks);
            this.EnsureHalo(owner, stacks);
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
            if (this.holyLight != null)
            {
                this.holyLight.enabled = false;
            }

            if (this.halo != null)
            {
                this.halo.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            this.Clear();
            if (this.holyLight != null)
            {
                Destroy(this.holyLight.gameObject);
            }

            if (this.halo != null)
            {
                Destroy(this.halo);
            }

            if (this.haloMaterial != null)
            {
                Destroy(this.haloMaterial);
            }
        }

        public static void PulseInfuse(GameObject owner, int stacks)
        {
            if (owner == null)
            {
                return;
            }

            SignatureAbilityPulseFeedback.Play(
                owner.transform.position + (Vector3.up * 1.1f),
                1.1f + (0.25f * stacks),
                new Color(1f, 0.92f, 0.45f, 1f),
                0.28f);
        }

        public static void PlayBurst(Vector3 center, int stacks)
        {
            SignatureAbilityPulseFeedback.Play(
                center,
                1.6f + (0.45f * stacks),
                new Color(1f, 0.95f, 0.55f, 1f),
                0.34f);
            SignatureAbilityPulseFeedback.Play(
                center,
                0.9f + (0.2f * stacks),
                new Color(1f, 1f, 0.85f, 1f),
                0.18f);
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

        private void EnsureLight(GameObject owner, int stacks)
        {
            if (this.holyLight == null)
            {
                var host = new GameObject("PROTOTYPE Smite Light");
                host.transform.SetParent(owner.transform, false);
                host.transform.localPosition = new Vector3(0.35f, 1.15f, 0f);
                this.holyLight = host.AddComponent<Light>();
                this.holyLight.type = LightType.Point;
                this.holyLight.shadows = LightShadows.None;
            }

            this.holyLight.enabled = true;
            this.holyLight.color = new Color(1f, 0.9f, 0.45f, 1f);
            this.holyLight.range = 3.2f + (0.45f * stacks);
            this.holyLight.intensity = 2.4f + (1.1f * stacks);
        }

        private void EnsureHalo(GameObject owner, int stacks)
        {
            if (this.halo == null)
            {
                this.halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                this.halo.name = "PROTOTYPE Smite Halo";
                Destroy(this.halo.GetComponent<Collider>());
                this.halo.transform.SetParent(owner.transform, false);
                var renderer = this.halo.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                this.haloMaterial = CreateHaloMaterial();
                renderer.sharedMaterial = this.haloMaterial;
            }

            this.halo.SetActive(true);
            this.halo.transform.localPosition = new Vector3(0.55f, 1.15f, 0f);
            var scale = 0.12f + (0.04f * stacks);
            this.halo.transform.localScale = Vector3.one * scale;
        }

        private static Material CreateHaloMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
            var material = new Material(shader)
            {
                name = "PROTOTYPE Smite Halo",
                hideFlags = HideFlags.HideAndDontSave,
            };
            var color = new Color(1f, 0.93f, 0.4f, 1f);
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
    }
}
