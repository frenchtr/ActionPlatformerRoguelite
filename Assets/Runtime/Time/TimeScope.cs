using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Created only by <see cref="TimeClock"/>. Callers hold <see cref="ITimeScope"/>.
    /// </summary>
    public sealed class TimeScope : ITimeScope
    {
        private readonly TimeClock clock;
        private readonly bool composed;
        private readonly List<TweenMember> tweens = new();
        private readonly List<SequenceMember> sequences = new();
        private readonly List<DirectorMember> directors = new();

        private float scale = 1f;
        private bool hasScale;
        private bool disposed;

        internal TimeScope(TimeClock clock, bool composed)
        {
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.composed = composed;
        }

        public float Scale => this.scale;

        internal bool IsComposed => this.composed;

        internal bool IsActive => !this.disposed;

        public void SetScale(float scale)
        {
            if (this.disposed || scale < 0f)
            {
                return;
            }

            if (this.hasScale && this.scale == scale)
            {
                return;
            }

            this.scale = scale;
            this.hasScale = true;
            if (this.composed)
            {
                this.clock.NotifyChanged();
                return;
            }

            this.ApplyToMembers();
        }

        public void Adopt(Tween tween)
        {
            this.RequireLocal();
            if (!tween.isAlive)
            {
                return;
            }

            var previous = tween.timeScale;
            tween.timeScale = this.scale;
            this.tweens.Add(new TweenMember(tween, previous));
        }

        public void Adopt(Sequence sequence)
        {
            this.RequireLocal();
            if (!sequence.isAlive)
            {
                return;
            }

            var previous = sequence.timeScale;
            sequence.timeScale = this.scale;
            this.sequences.Add(new SequenceMember(sequence, previous));
        }

        public void Adopt(PlayableDirector director)
        {
            this.RequireLocal();
            if (director == null)
            {
                throw new ArgumentNullException(nameof(director));
            }

            var previous = ReadSpeed(director);
            WriteSpeed(director, this.scale);
            this.directors.Add(new DirectorMember(director, previous));
        }

        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            if (!this.composed)
            {
                this.RestoreMembers();
            }

            this.clock.Unregister(this);
        }

        private void RequireLocal()
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(TimeScope));
            }

            if (this.composed)
            {
                throw new InvalidOperationException(
                    "A composed scope only contributes to the gameplay clock.");
            }
        }

        private void ApplyToMembers()
        {
            for (var i = 0; i < this.tweens.Count; i++)
            {
                var tween = this.tweens[i].Tween;
                if (tween.isAlive)
                {
                    tween.timeScale = this.scale;
                }
            }

            for (var i = 0; i < this.sequences.Count; i++)
            {
                var sequence = this.sequences[i].Sequence;
                if (sequence.isAlive)
                {
                    sequence.timeScale = this.scale;
                }
            }

            for (var i = 0; i < this.directors.Count; i++)
            {
                WriteSpeed(this.directors[i].Director, this.scale);
            }
        }

        private void RestoreMembers()
        {
            for (var i = 0; i < this.tweens.Count; i++)
            {
                var member = this.tweens[i];
                var tween = member.Tween;
                if (tween.isAlive)
                {
                    tween.timeScale = member.PreviousScale;
                }
            }

            for (var i = 0; i < this.sequences.Count; i++)
            {
                var member = this.sequences[i];
                var sequence = member.Sequence;
                if (sequence.isAlive)
                {
                    sequence.timeScale = member.PreviousScale;
                }
            }

            for (var i = 0; i < this.directors.Count; i++)
            {
                var member = this.directors[i];
                WriteSpeed(member.Director, member.PreviousSpeed);
            }

            this.tweens.Clear();
            this.sequences.Clear();
            this.directors.Clear();
        }

        private static double ReadSpeed(PlayableDirector director)
        {
            var graph = director.playableGraph;
            if (!graph.IsValid() || graph.GetRootPlayableCount() == 0)
            {
                return 1d;
            }

            return graph.GetRootPlayable(0).GetSpeed();
        }

        private static void WriteSpeed(PlayableDirector director, double speed)
        {
            if (director == null)
            {
                return;
            }

            var graph = director.playableGraph;
            if (!graph.IsValid() || graph.GetRootPlayableCount() == 0)
            {
                return;
            }

            graph.GetRootPlayable(0).SetSpeed(speed);
        }

        private readonly struct TweenMember
        {
            public TweenMember(Tween tween, float previousScale)
            {
                this.Tween = tween;
                this.PreviousScale = previousScale;
            }

            public Tween Tween { get; }

            public float PreviousScale { get; }
        }

        private readonly struct SequenceMember
        {
            public SequenceMember(Sequence sequence, float previousScale)
            {
                this.Sequence = sequence;
                this.PreviousScale = previousScale;
            }

            public Sequence Sequence { get; }

            public float PreviousScale { get; }
        }

        private readonly struct DirectorMember
        {
            public DirectorMember(PlayableDirector director, double previousSpeed)
            {
                this.Director = director;
                this.PreviousSpeed = previousSpeed;
            }

            public PlayableDirector Director { get; }

            public double PreviousSpeed { get; }
        }
    }
}
