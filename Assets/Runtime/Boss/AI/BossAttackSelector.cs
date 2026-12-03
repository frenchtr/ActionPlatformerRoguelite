using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Utility-style decision maker: scores every move for the current situation and rolls
    /// among the best. Scores are sharpened so a clearly good move usually wins, while
    /// repeats are suppressed so the fight does not feel scripted or spammy.
    /// Pure logic; no scene access.
    /// </summary>
    public sealed class BossAttackSelector
    {
        public const float Sharpness = 2f;
        public const float BeforeLastPenalty = 0.5f;

        private readonly IReadOnlyList<BossMoveProfile> moves;
        private readonly Func<float> nextRandom;

        public BossAttackSelector(IReadOnlyList<BossMoveProfile> moves, Func<float> nextRandom = null)
        {
            this.moves = moves != null && moves.Count > 0 ? moves : BossMoveProfile.CreateBossDefaults();
            this.nextRandom = nextRandom ?? (() => UnityEngine.Random.value);
        }

        public BossAttackKind? Last { get; private set; }

        public BossAttackKind? BeforeLast { get; private set; }

        public int MoveCount => this.moves.Count;

        public BossAttackKind MoveKindAt(int index)
        {
            return this.moves[index].Kind;
        }

        /// <summary>
        /// Fills <paramref name="scores"/> with the final score per move (index-aligned with the moves list).
        /// </summary>
        public void ScoreAll(in BossSituation situation, float[] scores, bool applyRepeatPenalty = true)
        {
            for (var i = 0; i < this.moves.Count; i++)
            {
                var kind = this.moves[i].Kind;
                var score = this.moves[i].Score(in situation);

                if (applyRepeatPenalty)
                {
                    if (this.Last == kind)
                    {
                        score = 0f;
                    }
                    else if (this.BeforeLast == kind)
                    {
                        score *= BeforeLastPenalty;
                    }
                }

                scores[i] = score;
            }
        }

        public BossAttackKind Choose(in BossSituation situation)
        {
            var scores = new float[this.moves.Count];
            this.ScoreAll(in situation, scores);
            if (this.TryRoll(scores, out var chosen))
            {
                return chosen;
            }

            this.ScoreAll(in situation, scores, false);
            return this.TryRoll(scores, out chosen) ? chosen : BossAttackKind.Slash;
        }

        /// <summary>
        /// Remembers an attack that actually started so the next choice avoids repeating it.
        /// </summary>
        public void Record(BossAttackKind kind)
        {
            this.BeforeLast = this.Last;
            this.Last = kind;
        }

        private bool TryRoll(float[] scores, out BossAttackKind chosen)
        {
            var total = 0f;
            for (var i = 0; i < scores.Length; i++)
            {
                scores[i] = scores[i] > 0f ? Mathf.Pow(scores[i], Sharpness) : 0f;
                total += scores[i];
            }

            chosen = BossAttackKind.Slash;
            if (total <= 0f)
            {
                return false;
            }

            var roll = Mathf.Clamp01(this.nextRandom()) * total;
            var lastPositive = -1;
            for (var i = 0; i < scores.Length; i++)
            {
                if (scores[i] <= 0f)
                {
                    continue;
                }

                lastPositive = i;
                roll -= scores[i];
                if (roll <= 0f)
                {
                    chosen = this.moves[i].Kind;
                    return true;
                }
            }

            chosen = this.moves[lastPositive].Kind;
            return true;
        }
    }
}
