using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Global time-scale owner. Scopes stack by id; the highest priority wins.
    /// </summary>
    public sealed class TimeService : ITimeService
    {
        private readonly Dictionary<string, ScopeState> scopes = new();

        public float EffectiveScale { get; private set; } = 1f;

        public bool IsPaused => this.EffectiveScale <= 0f;

        public TimeScopeHandle BeginScope(string id, float scale, int priority)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Scope id is required.", nameof(id));
            }

            scale = Mathf.Max(0f, scale);
            this.scopes[id] = new ScopeState(scale, priority);
            this.Apply();
            return new TimeScopeHandle(this, id);
        }

        public void ClearScope(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return;
            }

            if (!this.scopes.Remove(id))
            {
                return;
            }

            this.Apply();
        }

        private void Apply()
        {
            var effective = 1f;
            var bestPriority = int.MinValue;
            var hasScope = false;

            foreach (var pair in this.scopes)
            {
                var state = pair.Value;
                if (!hasScope || state.Priority > bestPriority)
                {
                    hasScope = true;
                    bestPriority = state.Priority;
                    effective = state.Scale;
                }
            }

            this.EffectiveScale = effective;
            UnityEngine.Time.timeScale = effective;
        }

        private readonly struct ScopeState
        {
            public ScopeState(float scale, int priority)
            {
                this.Scale = scale;
                this.Priority = priority;
            }

            public float Scale { get; }

            public int Priority { get; }
        }
    }
}
