using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public static class BoonWeights
    {
        public const float Default = 1f;

        public static float Clamp(float weight)
        {
            return weight < 0f ? 0f : weight;
        }

        public static float Get(BoonWeightEntry[] entries, IBoon boon)
        {
            if (boon == null || entries == null)
            {
                return Default;
            }

            var asset = boon as ScriptableObject;
            if (asset == null)
            {
                return Default;
            }

            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry != null && ReferenceEquals(entry.Boon, asset))
                {
                    return Clamp(entry.Weight);
                }
            }

            return Default;
        }
    }

    [Serializable]
    public sealed class BoonWeightEntry
    {
        [SerializeField]
        private ScriptableObject boon;

        [SerializeField]
        private float weight = BoonWeights.Default;

        public ScriptableObject Boon => this.boon;

        public float Weight => BoonWeights.Clamp(this.weight);
    }
}
