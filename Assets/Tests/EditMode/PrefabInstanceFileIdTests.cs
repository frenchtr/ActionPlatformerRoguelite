using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class PrefabInstanceFileIdTests
    {
        static readonly Regex Anchor = new Regex(@"^--- !u!(\d+) &(-?\d+)", RegexOptions.Multiline);
        static readonly Regex SourcePrefab = new Regex(
            @"m_SourcePrefab:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-f]{32})");
        static readonly Regex LocalPrefabInstance = new Regex(
            @"m_PrefabInstance:\s*\{fileID:\s*(-?\d+)\}");

        [Test]
        public void InstanceFileIds_DoNotCollideWithSourcePrefab()
        {
            var assets = UnityEngine.Application.dataPath;
            var guidToPrefab = BuildPrefabGuidMap(assets);
            var prefabIds = new Dictionary<string, HashSet<string>>();
            foreach (var prefabPath in guidToPrefab.Values)
                prefabIds[prefabPath] = ReadAnchors(prefabPath);

            var collisions = new List<string>();
            foreach (var path in EnumerateHosts(assets))
            {
                foreach (var collision in FindCollisions(path, assets, guidToPrefab, prefabIds))
                    collisions.Add(collision);
            }

            Assert.That(
                collisions,
                Is.Empty,
                "Play mode asserts fidA != fidB when a prefab instance file ID matches an object in the source prefab.\n"
                + string.Join("\n", collisions));
        }

        static Dictionary<string, string> BuildPrefabGuidMap(string assets)
        {
            var map = new Dictionary<string, string>();
            foreach (var prefabPath in Directory.EnumerateFiles(assets, "*.prefab", SearchOption.AllDirectories))
            {
                var metaPath = prefabPath + ".meta";
                if (!File.Exists(metaPath))
                    continue;

                var match = Regex.Match(File.ReadAllText(metaPath), @"^guid:\s*([0-9a-f]{32})\s*$", RegexOptions.Multiline);
                if (match.Success)
                    map[match.Groups[1].Value] = prefabPath;
            }

            return map;
        }

        static IEnumerable<string> EnumerateHosts(string assets)
        {
            foreach (var path in Directory.EnumerateFiles(assets, "*.unity", SearchOption.AllDirectories))
            {
                if (path.Replace('\\', '/').Contains("/ThirdParty/"))
                    continue;
                yield return path;
            }

            foreach (var path in Directory.EnumerateFiles(assets, "*.prefab", SearchOption.AllDirectories))
            {
                if (path.Replace('\\', '/').Contains("/ThirdParty/"))
                    continue;
                yield return path;
            }
        }

        static List<string> FindCollisions(
            string path,
            string assets,
            Dictionary<string, string> guidToPrefab,
            Dictionary<string, HashSet<string>> prefabIds)
        {
            var collisions = new List<string>();
            var objects = ParseObjects(path);
            var groups = new Dictionary<string, List<YamlObject>>();
            foreach (var yamlObject in objects)
            {
                if (yamlObject.Type == "1001")
                    AddMember(groups, yamlObject.Id, yamlObject);
                else if (!string.IsNullOrEmpty(yamlObject.PrefabInstanceId) && yamlObject.PrefabInstanceId != "0")
                    AddMember(groups, yamlObject.PrefabInstanceId, yamlObject);
            }

            foreach (var group in groups.Values)
            {
                YamlObject instance = null;
                foreach (var yamlObject in group)
                {
                    if (yamlObject.Type == "1001")
                    {
                        instance = yamlObject;
                        break;
                    }
                }

                if (instance == null || string.IsNullOrEmpty(instance.SourceGuid))
                    continue;

                if (!guidToPrefab.TryGetValue(instance.SourceGuid, out var sourcePath))
                    continue;

                var sourceIds = prefabIds[sourcePath];
                foreach (var member in group)
                {
                    if (!sourceIds.Contains(member.Id))
                        continue;

                    collisions.Add(
                        Relative(path, assets)
                        + " instance "
                        + instance.Id
                        + " reuses file ID "
                        + member.Id
                        + " from "
                        + Relative(sourcePath, assets));
                }
            }

            return collisions;
        }

        static void AddMember(Dictionary<string, List<YamlObject>> groups, string id, YamlObject yamlObject)
        {
            if (!groups.TryGetValue(id, out var members))
            {
                members = new List<YamlObject>();
                groups[id] = members;
            }

            members.Add(yamlObject);
        }

        static List<YamlObject> ParseObjects(string path)
        {
            var objects = new List<YamlObject>();
            var lines = File.ReadAllLines(path);
            YamlObject current = null;
            var body = new List<string>();
            for (var i = 0; i < lines.Length; i++)
            {
                var match = Anchor.Match(lines[i]);
                if (!match.Success || match.Index != 0)
                {
                    if (current != null)
                        body.Add(lines[i]);
                    continue;
                }

                Flush(objects, current, body);
                current = new YamlObject { Type = match.Groups[1].Value, Id = match.Groups[2].Value };
                body.Clear();
                body.Add(lines[i]);
            }

            Flush(objects, current, body);
            return objects;
        }

        static void Flush(List<YamlObject> objects, YamlObject current, List<string> body)
        {
            if (current == null)
                return;

            var text = string.Join("\n", body);
            var source = SourcePrefab.Match(text);
            if (source.Success)
                current.SourceGuid = source.Groups[1].Value;

            var instance = LocalPrefabInstance.Match(text);
            if (instance.Success)
                current.PrefabInstanceId = instance.Groups[1].Value;

            objects.Add(current);
        }

        static HashSet<string> ReadAnchors(string path)
        {
            var ids = new HashSet<string>();
            foreach (Match match in Anchor.Matches(File.ReadAllText(path)))
                ids.Add(match.Groups[2].Value);

            return ids;
        }

        static string Relative(string path, string assets)
        {
            var root = Directory.GetParent(assets).FullName;
            if (path.StartsWith(root))
                return path.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return path;
        }

        sealed class YamlObject
        {
            public string Type;
            public string Id;
            public string SourceGuid;
            public string PrefabInstanceId;
        }
    }
}
