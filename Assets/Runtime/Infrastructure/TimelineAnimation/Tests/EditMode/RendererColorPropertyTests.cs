using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RendererColorPropertyTests
    {
        private GameObject go;
        private MeshRenderer renderer;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            this.go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.renderer = this.go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default");
            this.material = new Material(shader);
            if (this.material.HasProperty("_BaseColor"))
            {
                this.material.SetColor("_BaseColor", Color.green);
            }

            this.renderer.sharedMaterial = this.material;
            this.renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        [TearDown]
        public void TearDown()
        {
            if (this.material != null)
            {
                Object.DestroyImmediate(this.material);
            }

            if (this.go != null)
            {
                Object.DestroyImmediate(this.go);
            }
        }

        [Test]
        public void Write_SetsBaseColorOnPropertyBlock_WithoutMutatingSharedMaterial()
        {
            if (!this.material.HasProperty("_BaseColor"))
            {
                Assert.Ignore("URP Lit/Unlit _BaseColor not available in this environment.");
            }

            var sharedBefore = this.material.GetColor("_BaseColor");
            var property = new RendererColorProperty(this.renderer);
            property.Write(new Color(1f, 0.2f, 0.1f, 0.5f));

            Assert.That(this.material.GetColor("_BaseColor"), Is.EqualTo(sharedBefore));

            var block = new MaterialPropertyBlock();
            this.renderer.GetPropertyBlock(block, 0);
            var written = block.GetColor("_BaseColor");
            Assert.That(written.r, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(written.g, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(written.a, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void Read_ReturnsWrittenPropertyBlockColor()
        {
            if (!this.material.HasProperty("_BaseColor"))
            {
                Assert.Ignore("URP Lit/Unlit _BaseColor not available in this environment.");
            }

            var property = new RendererColorProperty(this.renderer);
            var expected = new Color(0.1f, 0.8f, 1f, 0.6f);
            property.Write(expected);

            var read = property.Read();
            Assert.That(read.r, Is.EqualTo(expected.r).Within(1e-4f));
            Assert.That(read.g, Is.EqualTo(expected.g).Within(1e-4f));
            Assert.That(read.b, Is.EqualTo(expected.b).Within(1e-4f));
            Assert.That(read.a, Is.EqualTo(expected.a).Within(1e-4f));
        }
    }
}
