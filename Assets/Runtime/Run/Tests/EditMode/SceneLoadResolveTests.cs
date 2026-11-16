using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class SceneLoadResolveTests
    {
        [Test]
        public void TryFindExclusiveNewScene_False_WhenSceneNameEmpty()
        {
            var known = new HashSet<ulong> { 1UL, 2UL };
            Assert.That(
                SceneLoadResolve.TryFindExclusiveNewScene(string.Empty, known, out _),
                Is.False);
            Assert.That(
                SceneLoadResolve.TryFindExclusiveNewScene(null, known, out _),
                Is.False);
        }

        [Test]
        public void TryFindExclusiveNewScene_False_WhenKnownHandlesNull()
        {
            Assert.That(
                SceneLoadResolve.TryFindExclusiveNewScene("Gate", null, out _),
                Is.False);
        }

        [Test]
        public void TryFindExclusiveNewScene_False_WhenAllLoadedScenesAlreadyKnown()
        {
            var known = SceneLoadResolve.CaptureLoadedSceneHandles();
            // Every currently loaded scene is "known", so nothing is exclusive/new.
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                Assert.That(
                    SceneLoadResolve.TryFindExclusiveNewScene(scene.name, known, out _),
                    Is.False,
                    $"Expected no exclusive scene for already-known '{scene.name}'");
            }
        }

        [Test]
        public void CaptureLoadedSceneHandles_ContainsOnlyLoadedValidScenes()
        {
            var handles = SceneLoadResolve.CaptureLoadedSceneHandles();
            Assert.That(handles, Is.Not.Null);

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    Assert.That(handles.Contains(scene.handle.GetRawData()), Is.True);
                }
            }
        }
    }
}
