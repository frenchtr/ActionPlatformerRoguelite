using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Keeps elites out of the opening, then raises their weight for the last stretch of the run.
    /// </summary>
    public sealed class RunDepthWeightDirector : IRoomSequenceWeightDirector
    {
        public const int EarlyMidCount = 8;

        public const int LateMidCount = 10;

        public const float LateEliteWeight = 22f;

        public const float LateRestScale = 0.7f;

        public void ModifyWeights(in RoomSequenceWeightContext context, float[] weightsByRoomType)
        {
            if (weightsByRoomType == null)
            {
                return;
            }

            var midCount = context.MidRoomCount;
            var lateStart = Mathf.Max(EarlyMidCount, midCount - LateMidCount);
            if (context.MidIndex < EarlyMidCount)
            {
                var elite = Weight(weightsByRoomType, RoomType.Elite);
                SetWeight(weightsByRoomType, RoomType.Horde, Weight(weightsByRoomType, RoomType.Horde) + elite);
                SetWeight(weightsByRoomType, RoomType.Elite, 0f);
                return;
            }

            if (context.MidIndex < lateStart)
            {
                return;
            }

            SetWeight(weightsByRoomType, RoomType.Elite, LateEliteWeight);
            SetWeight(
                weightsByRoomType,
                RoomType.Rest,
                Weight(weightsByRoomType, RoomType.Rest) * LateRestScale);
        }

        private static float Weight(float[] weights, RoomType type)
        {
            var index = (int)type;
            if (index < 0 || index >= weights.Length)
            {
                return 0f;
            }

            return Mathf.Max(0f, weights[index]);
        }

        private static void SetWeight(float[] weights, RoomType type, float value)
        {
            var index = (int)type;
            if (index < 0 || index >= weights.Length)
            {
                return;
            }

            weights[index] = Mathf.Max(0f, value);
        }
    }
}
