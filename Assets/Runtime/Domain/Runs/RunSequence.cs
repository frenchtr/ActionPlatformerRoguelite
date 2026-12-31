using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// The Sequence entity: the ordered list of Segments spawned for a run.
    /// A Segment is a Room or a Passage.
    /// </summary>
    public sealed class RunSequence
    {
        private readonly IRunSequenceSource source;

        public RunSequence(IRunSequenceSource source)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
            if (this.source.Count < 2)
            {
                throw new ArgumentException("Run sequence must contain at least two entries.", nameof(source));
            }
        }

        public int Count => this.source.Count;

        public int StartHomeIndex => 0;

        public int TrailingHomeIndex => this.Count - 1;

        public string GetSceneName(int index) => this.source.GetEntry(index).SceneName;

        public RoomType GetRoomType(int index) => this.source.GetEntry(index).RoomType;

        public int FindLastIndex(RoomType roomType)
        {
            for (var i = this.Count - 1; i >= 0; i--)
            {
                if (this.GetRoomType(i) == roomType)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FindFirstIndex(RoomType roomType)
        {
            for (var i = 0; i < this.Count; i++)
            {
                if (this.GetRoomType(i) == roomType)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
