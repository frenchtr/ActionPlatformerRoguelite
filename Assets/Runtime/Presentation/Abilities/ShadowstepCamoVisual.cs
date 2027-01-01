using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Halo-style camo while Shadowstep Stage 1 cloak is active. Swaps the player's
    /// mesh materials for the authored cloak material so the silhouette stays readable,
    /// then restores the original look as soon as the cloak breaks.
    /// </summary>
    public sealed class ShadowstepCamoVisual : MonoBehaviour
    {
        private const string CloakShaderName = "ActionPlatformerRoguelite/ShadowstepCloak";

        [SerializeField]
        private ShadowstepDelivery controller;

        [SerializeField]
        private Material cloakMaterial;

        private readonly List<Renderer> cloakedRenderers = new();
        private readonly List<Material[]> cloakedMaterials = new();
        private Material runtimeCloakMaterial;
        private bool applied;

        public bool CamoVisible => this.applied;

        public Material CloakMaterial
        {
            get => this.cloakMaterial;
            set => this.cloakMaterial = value;
        }

        private void Update()
        {
            this.Apply();
        }

        private void OnDisable()
        {
            this.Restore();
        }

        private void OnDestroy()
        {
            this.Restore();
            if (this.runtimeCloakMaterial != null)
            {
                DestroyMaterial(this.runtimeCloakMaterial);
                this.runtimeCloakMaterial = null;
            }
        }

        public void Apply()
        {
            var cloaked = this.controller != null && this.controller.IsCloaked;
            if (!cloaked)
            {
                this.Restore();
                return;
            }

            if (this.applied && this.cloakedRenderers.Count == this.CountEligibleRenderers())
            {
                return;
            }

            this.Restore();
            this.ApplyCloak();
        }

        private void ApplyCloak()
        {
            var material = this.ResolveCloakMaterial();
            var owner = this.ResolveOwner();
            if (material == null || owner == null)
            {
                return;
            }

            var renderers = owner.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!IsEligible(renderer))
                {
                    continue;
                }

                this.cloakedRenderers.Add(renderer);
                this.cloakedMaterials.Add(renderer.sharedMaterials);
                var cloakedSlots = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                for (var slot = 0; slot < cloakedSlots.Length; slot++)
                {
                    cloakedSlots[slot] = material;
                }

                renderer.sharedMaterials = cloakedSlots;
            }

            this.applied = this.cloakedRenderers.Count > 0;
        }

        private void Restore()
        {
            for (var i = 0; i < this.cloakedRenderers.Count; i++)
            {
                if (this.cloakedRenderers[i] != null && this.cloakedMaterials[i] != null)
                {
                    this.cloakedRenderers[i].sharedMaterials = this.cloakedMaterials[i];
                }
            }

            this.cloakedRenderers.Clear();
            this.cloakedMaterials.Clear();
            this.applied = false;
        }

        private int CountEligibleRenderers()
        {
            var owner = this.ResolveOwner();
            if (owner == null)
            {
                return 0;
            }

            var count = 0;
            var renderers = owner.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (IsEligible(renderers[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private GameObject ResolveOwner()
        {
            var caster = this.GetComponentInParent<AbilityCasterModule>();
            if (caster != null)
            {
                return caster.gameObject;
            }

            return this.transform.parent != null ? this.transform.parent.gameObject : this.gameObject;
        }

        private Material ResolveCloakMaterial()
        {
            if (this.cloakMaterial != null)
            {
                return this.cloakMaterial;
            }

            if (this.runtimeCloakMaterial != null)
            {
                return this.runtimeCloakMaterial;
            }

            var shader = Shader.Find(CloakShaderName);
            if (shader == null)
            {
                return null;
            }

            this.runtimeCloakMaterial = new Material(shader)
            {
                name = "Shadowstep Cloak",
                hideFlags = HideFlags.HideAndDontSave,
            };
            return this.runtimeCloakMaterial;
        }

        private static bool IsEligible(Renderer renderer)
        {
            return renderer != null
                && renderer.enabled
                && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer);
        }

        private static void DestroyMaterial(Material material)
        {
            if (UnityEngine.Application.isPlaying)
            {
                Destroy(material);
            }
            else
            {
                DestroyImmediate(material);
            }
        }
    }
}
