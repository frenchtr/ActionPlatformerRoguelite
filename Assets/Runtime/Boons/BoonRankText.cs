using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public static class BoonRankText
    {
        public static string Describe(string description, string format, BoonRankMode mode, float[] values, int rank)
        {
            if (rank < 1
                || mode != BoonRankMode.Absolute
                || string.IsNullOrEmpty(format)
                || values == null
                || rank > values.Length)
            {
                return description ?? string.Empty;
            }

            var percent = Mathf.RoundToInt(values[rank - 1] * 100f);
            return string.Format(format, percent);
        }

        public static float ValueAt(float[] values, int rank, float fallback)
        {
            if (values == null || rank < 1 || rank > values.Length)
            {
                return fallback;
            }

            return values[rank - 1];
        }
    }
}
