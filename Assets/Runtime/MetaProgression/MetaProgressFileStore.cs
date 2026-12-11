using System;
using System.IO;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    public sealed class MetaProgressFileStore : IMetaProgressStore
    {
        private readonly string path;

        public MetaProgressFileStore(string path = null)
        {
            this.path = string.IsNullOrEmpty(path)
                ? System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "meta-progress.json")
                : path;
        }

        public string FilePath => this.path;

        public MetaProgressData Load()
        {
            if (!File.Exists(this.path))
            {
                return new MetaProgressData();
            }

            try
            {
                var json = File.ReadAllText(this.path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new MetaProgressData();
                }

                var data = JsonUtility.FromJson<MetaProgressData>(json);
                if (data == null)
                {
                    return new MetaProgressData();
                }

                data.ownedUpgradeIds ??= Array.Empty<string>();
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MetaProgressFileStore] Failed to load '{this.path}': {exception.Message}");
                return new MetaProgressData();
            }
        }

        public void Save(MetaProgressData data)
        {
            if (data == null)
            {
                return;
            }

            data.ownedUpgradeIds ??= Array.Empty<string>();

            try
            {
                var directory = System.IO.Path.GetDirectoryName(this.path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(this.path, json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MetaProgressFileStore] Failed to save '{this.path}': {exception.Message}");
            }
        }
    }
}
