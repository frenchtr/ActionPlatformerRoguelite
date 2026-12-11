using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class LevelModuleLinkTests
    {
        private GameObject westGo;
        private GameObject eastGo;
        private LevelModule west;
        private LevelModule east;

        [SetUp]
        public void SetUp()
        {
            this.westGo = CreateModule("West", out this.west, new Vector3(0f, 0f, 0f));
            this.eastGo = CreateModule("East", out this.east, new Vector3(10f, 0f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            if (this.westGo != null)
            {
                Object.DestroyImmediate(this.westGo);
            }

            if (this.eastGo != null)
            {
                Object.DestroyImmediate(this.eastGo);
            }
        }

        [Test]
        public void LinkAdjacent_SetsMutualLinks()
        {
            LevelModule.LinkAdjacent(this.west, this.east);

            Assert.That(this.west.LinkedNext, Is.SameAs(this.east));
            Assert.That(this.east.LinkedPrevious, Is.SameAs(this.west));
            Assert.That(this.west.GetNextModule(), Is.SameAs(this.east));
            Assert.That(this.east.GetPreviousModule(), Is.SameAs(this.west));
        }

        [Test]
        public void SnapAndLinkPreviousOntoNext_AlignsAndLinks()
        {
            // Place east coupler at (20,0,0), west next at (5,0,0) so snap moves east west-ward.
            this.west.NextCoupler.transform.position = new Vector3(5f, 0f, 0f);
            this.east.PreviousCoupler.transform.position = new Vector3(20f, 0f, 0f);
            this.east.transform.position = new Vector3(20f, 0f, 0f);

            LevelModuleAlign.SnapAndLinkPreviousOntoNext(this.east, this.west);

            Assert.That(
                Vector3.Distance(this.east.PreviousCoupler.Position, this.west.NextCoupler.Position),
                Is.LessThan(0.001f));
            Assert.That(this.west.LinkedNext, Is.SameAs(this.east));
            Assert.That(this.east.LinkedPrevious, Is.SameAs(this.west));
        }

        [Test]
        public void ClearLinks_ClearsBothSides()
        {
            LevelModule.LinkAdjacent(this.west, this.east);
            this.east.ClearLinks();

            Assert.That(this.east.LinkedPrevious, Is.Null);
            Assert.That(this.east.LinkedNext, Is.Null);
            Assert.That(this.west.LinkedNext, Is.Null);
        }

        private static GameObject CreateModule(string name, out LevelModule module, Vector3 position)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            module = root.AddComponent<LevelModule>();

            var nextGo = new GameObject("Next");
            nextGo.transform.SetParent(root.transform, false);
            nextGo.transform.localPosition = new Vector3(1f, 0f, 0f);
            var next = nextGo.AddComponent<Coupler>();

            var prevGo = new GameObject("Previous");
            prevGo.transform.SetParent(root.transform, false);
            prevGo.transform.localPosition = new Vector3(-1f, 0f, 0f);
            var prev = prevGo.AddComponent<Coupler>();

            var so = new SerializedLevelModule(module);
            so.SetCouplers(next, prev);
            next.SetModule(module);
            prev.SetModule(module);
            return root;
        }

        /// <summary>Tiny helper to assign private SerializeFields without an editor assembly.</summary>
        private sealed class SerializedLevelModule
        {
            private readonly LevelModule module;

            public SerializedLevelModule(LevelModule module)
            {
                this.module = module;
            }

            public void SetCouplers(Coupler next, Coupler previous)
            {
                var type = typeof(LevelModule);
                type.GetField(
                        "next",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(this.module, next);
                type.GetField(
                        "previous",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(this.module, previous);
            }
        }
    }
}
