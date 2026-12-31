using System.Collections;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class RendererColorTweenTimelineTests
    {
        private GameObject root;
        private MeshRenderer meshRenderer;
        private Material material;
        private PlayableDirector director;
        private TimelineAsset timeline;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("RendererColorTimelineTestRoot");
            this.director = this.root.AddComponent<PlayableDirector>();
            this.timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            this.director.playableAsset = this.timeline;
            this.director.timeUpdateMode = DirectorUpdateMode.Manual;

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(this.root.transform, false);
            this.meshRenderer = cube.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default");
            this.material = new Material(shader);
            if (this.material.HasProperty("_BaseColor"))
            {
                this.material.SetColor("_BaseColor", Color.white);
            }

            this.meshRenderer.sharedMaterial = this.material;
        }

        [TearDown]
        public void TearDown()
        {
            if (this.timeline != null)
            {
                Object.DestroyImmediate(this.timeline);
            }

            if (this.material != null)
            {
                Object.DestroyImmediate(this.material);
            }

            if (this.root != null)
            {
                Object.DestroyImmediate(this.root);
            }
        }

        [UnityTest]
        public IEnumerator RendererColor_EvaluatesThroughPropertyBlock()
        {
            if (!this.material.HasProperty("_BaseColor"))
            {
                Assert.Ignore("URP Lit/Unlit _BaseColor not available in this environment.");
            }

            var track = this.timeline.CreateTrack<RendererColorTweenTrack>(null, "Renderer Color");
            track.ConfigureForTests();
            this.director.SetGenericBinding(track, this.meshRenderer);

            var clip = track.CreateDefaultClip();
            clip.start = 0.0;
            clip.duration = 1.0;
            ((RendererColorTweenClip)clip.asset).ConfigureForTests(
                Color.white,
                new Color(1f, 0.2f, 0.1f, 0.55f),
                Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            var block = new MaterialPropertyBlock();
            this.meshRenderer.GetPropertyBlock(block, 0);
            var color = block.GetColor("_BaseColor");
            Assert.That(color.r, Is.EqualTo(1f).Within(0.05f));
            Assert.That(color.g, Is.EqualTo(0.2f).Within(0.05f));
            Assert.That(color.a, Is.EqualTo(0.55f).Within(0.05f));
            Assert.That(this.material.GetColor("_BaseColor"), Is.EqualTo(Color.white));
            yield return null;
        }
    }
}
