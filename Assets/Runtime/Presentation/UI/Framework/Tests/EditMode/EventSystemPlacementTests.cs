using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    /// <summary>
    /// APR-43: EventSystem belongs only under <c>UIRoot.prefab</c>. Nothing else may own or create one.
    /// </summary>
    public class EventSystemPlacementTests
    {
        private const string EventSystemScriptGuid = "76c392e42b5098c458856cdf6ecaaaa1";
        private const string InputSystemUiModuleGuid = "01614664b831546d2ae94a42149d80ac";
        private const string AllowedUiRootPrefab = "Assets/Runtime/Content/UI/UIRoot.prefab";

        [Test]
        public void EventSystem_DoesNotExistOutsideUIRootPrefab()
        {
            var outside = FindAssetPathsContainingGuid(EventSystemScriptGuid)
                .FindAll(path => path != AllowedUiRootPrefab);

            Assert.That(
                outside,
                Is.Empty,
                "EventSystem must not exist outside UIRoot.prefab (APR-43).");
        }

        [Test]
        public void InputSystemUIInputModule_DoesNotExistOutsideUIRootPrefab()
        {
            var outside = FindAssetPathsContainingGuid(InputSystemUiModuleGuid)
                .FindAll(path => path != AllowedUiRootPrefab);

            Assert.That(
                outside,
                Is.Empty,
                "InputSystemUIInputModule must not exist outside UIRoot.prefab (APR-43).");
        }

        [Test]
        public void RuntimeCode_DoesNotCreateEventSystem()
        {
            var offenders = new List<string>();
            foreach (var path in Directory.EnumerateFiles("Assets/Runtime/Content", "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(path);
                if (text.Contains("AddComponent<EventSystem>")
                    || text.Contains("AddComponent<UnityEngine.EventSystems.EventSystem>")
                    || text.Contains("new GameObject(\"EventSystem\""))
                {
                    offenders.Add(path.Replace('\\', '/'));
                }
            }

            Assert.That(offenders, Is.Empty, "Runtime code must not create EventSystem instances.");
        }

        private static List<string> FindAssetPathsContainingGuid(string guid)
        {
            var results = new List<string>();
            var paths = new HashSet<string>();

            foreach (var assetGuid in AssetDatabase.FindAssets("t:Prefab"))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(assetGuid));
            }

            foreach (var assetGuid in AssetDatabase.FindAssets("t:Scene"))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(assetGuid));
            }

            foreach (var path in paths)
            {
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                if (path.StartsWith("Assets/ThirdParty/")
                    || path.StartsWith("Assets/Plugins/")
                    || path.StartsWith("Packages/"))
                {
                    continue;
                }

                if (!path.EndsWith(".prefab") && !path.EndsWith(".unity"))
                {
                    continue;
                }

                if (File.ReadAllText(path).Contains(guid))
                {
                    results.Add(path);
                }
            }

            results.Sort();
            return results;
        }
    }
}
