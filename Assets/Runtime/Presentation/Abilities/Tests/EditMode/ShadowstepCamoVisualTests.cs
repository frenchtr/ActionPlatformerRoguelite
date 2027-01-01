using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ShadowstepCamoVisualTests
    {
        private readonly System.Collections.Generic.List<Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = this.spawned.Count - 1; i >= 0; i--)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();
        }

        [Test]
        public void Apply_SwapsPlayerMeshMaterialsWhileCloaked_AndRestoresWhenCloakBreaks()
        {
            var rig = this.CreateRig();
            var original = rig.Renderer.sharedMaterial;

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Camo.Apply();

            Assert.That(rig.Cost.IsCloaked, Is.True);
            Assert.That(rig.Camo.CamoVisible, Is.True);
            Assert.That(rig.Renderer.sharedMaterial, Is.SameAs(rig.CloakMaterial));
            Assert.That(rig.Renderer.sharedMaterial, Is.Not.SameAs(original));

            rig.Cost.BreakCloak();
            rig.Camo.Apply();

            Assert.That(rig.Camo.CamoVisible, Is.False);
            Assert.That(rig.Renderer.sharedMaterial, Is.SameAs(original));
        }

        [Test]
        public void Apply_LeavesParticleAndDisabledRenderersUnchanged()
        {
            var rig = this.CreateRig();
            var particleObject = new GameObject("CloakParticles");
            particleObject.transform.SetParent(rig.Owner.transform, false);
            this.spawned.Add(particleObject);
            var particles = particleObject.AddComponent<ParticleSystem>();
            var particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            var particleMaterial = particleRenderer.sharedMaterial;

            var hiddenObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hiddenObject.transform.SetParent(rig.Owner.transform, false);
            this.spawned.Add(hiddenObject);
            var hiddenRenderer = hiddenObject.GetComponent<MeshRenderer>();
            hiddenRenderer.enabled = false;
            var hiddenMaterial = hiddenRenderer.sharedMaterial;

            Assert.That(rig.Ability.TryCast(), Is.True);
            rig.Camo.Apply();

            Assert.That(particleRenderer.sharedMaterial, Is.SameAs(particleMaterial));
            Assert.That(hiddenRenderer.sharedMaterial, Is.SameAs(hiddenMaterial));
            Assert.That(particles, Is.Not.Null);
        }

        [Test]
        public void Prefab_WiresTheAuthoredCloakMaterial()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/Abilities/Shadowstep.prefab");
            Assert.That(prefab, Is.Not.Null);
            var camo = prefab.GetComponent<ShadowstepCamoVisual>();
            Assert.That(camo, Is.Not.Null);
            Assert.That(camo.CloakMaterial, Is.Not.Null);
            Assert.That(camo.CloakMaterial.shader, Is.Not.Null);
            Assert.That(
                camo.CloakMaterial.shader.name,
                Is.EqualTo("ActionPlatformerRoguelite/ShadowstepCloak"));
        }

        private Rig CreateRig()
        {
            var owner = new GameObject("ShadowstepCamoOwner");
            this.spawned.Add(owner);
            owner.AddComponent<AbilityCasterModule>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(owner.transform, false);
            this.spawned.Add(body);
            var renderer = body.GetComponent<MeshRenderer>();
            var original = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            original.name = "ShadowstepCamoOriginal";
            this.spawned.Add(original);
            renderer.sharedMaterial = original;

            var cloakMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            cloakMaterial.name = "ShadowstepCamoCloak";
            this.spawned.Add(cloakMaterial);

            var abilityGo = new GameObject("Shadowstep");
            abilityGo.transform.SetParent(owner.transform, false);
            this.spawned.Add(abilityGo);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cost = abilityGo.AddComponent<ShadowstepStageCost>();
            var delivery = abilityGo.AddComponent<ShadowstepDelivery>();
            delivery.StageCost = cost;
            var camo = abilityGo.AddComponent<ShadowstepCamoVisual>();
            camo.CloakMaterial = cloakMaterial;

            var serialized = new SerializedObject(camo);
            serialized.FindProperty("controller").objectReferenceValue = delivery;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ability.BindCaster(owner.GetComponent<AbilityCasterModule>());

            return new Rig
            {
                Owner = owner,
                Ability = ability,
                Cost = cost,
                Camo = camo,
                Renderer = renderer,
                CloakMaterial = cloakMaterial,
            };
        }

        private sealed class Rig
        {
            public GameObject Owner;
            public Ability Ability;
            public ShadowstepStageCost Cost;
            public ShadowstepCamoVisual Camo;
            public MeshRenderer Renderer;
            public Material CloakMaterial;
        }
    }
}
