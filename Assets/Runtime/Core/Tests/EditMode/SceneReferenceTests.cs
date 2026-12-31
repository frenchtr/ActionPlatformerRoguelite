using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Core;
using TravisRFrench.ActionPlatformerRoguelite.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SceneReferenceTests
    {
        private const string HubScenePath = "Assets/Scenes/Hub.unity";

        [Test]
        public void Default_IsUnassigned()
        {
            var scene = new SceneReference();

            Assert.That(scene.IsAssigned, Is.False);
            Assert.That(scene.SceneName, Is.Empty);
            Assert.That(scene.AssetGuid, Is.Empty);
        }

        [Test]
        public void Constructor_KeepsNameAndGuid()
        {
            var scene = new SceneReference("Gate", "abc123");

            Assert.That(scene.SceneName, Is.EqualTo("Gate"));
            Assert.That(scene.AssetGuid, Is.EqualTo("abc123"));
            Assert.That(scene.IsAssigned, Is.True);
        }

        [Test]
        public void Constructor_NullOrEmpty_BecomesEmptyStrings()
        {
            var fromNull = new SceneReference(null, null);
            var fromEmpty = new SceneReference(string.Empty, string.Empty);

            Assert.That(fromNull.SceneName, Is.Empty);
            Assert.That(fromNull.AssetGuid, Is.Empty);
            Assert.That(fromNull.IsAssigned, Is.False);
            Assert.That(fromEmpty.SceneName, Is.Empty);
            Assert.That(fromEmpty.AssetGuid, Is.Empty);
            Assert.That(fromEmpty.IsAssigned, Is.False);
        }

        [Test]
        public void HubScene_RoundTripsThroughGuid()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(HubScenePath);
            Assert.That(asset, Is.Not.Null);

            Assert.That(SceneReferenceAssets.TryDescribe(asset, out var sceneName, out var assetGuid), Is.True);
            Assert.That(sceneName, Is.EqualTo("Hub"));
            Assert.That(assetGuid, Is.Not.Empty);

            var resolved = SceneReferenceAssets.Resolve(assetGuid, sceneName);
            Assert.That(resolved, Is.EqualTo(asset));

            var byName = SceneReferenceAssets.Resolve(string.Empty, sceneName);
            Assert.That(byName, Is.EqualTo(asset));

            var reference = new SceneReference(sceneName, assetGuid);
            Assert.That(reference.SceneName, Is.EqualTo(sceneName));
            Assert.That(reference.AssetGuid, Is.EqualTo(assetGuid));
            Assert.That(reference.IsAssigned, Is.True);
        }
    }
}
