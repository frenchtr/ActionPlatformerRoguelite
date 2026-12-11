using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    public sealed class Experience : IExperience, IDisposable
    {
        private readonly IHasExperience entity;
        private readonly ISignalBus signalBus;
        private readonly float baseRequired;
        private readonly int startingLevel;
        private readonly Stat current;
        private readonly Stat required;
        private int level;
        private bool isProcessingLevelUps;
        private bool wasDisposed;
        private Func<float> getXpMultiplier;

        public int Level => this.level;
        public float BaseRequired => this.baseRequired;
        public Stat Current => this.current;
        public Stat Required => this.required;

        IStat IExperience.Current => this.current;
        IStat IExperience.Required => this.required;

        public Func<float> GetXpMultiplier
        {
            get => this.getXpMultiplier;
            set => this.getXpMultiplier = value;
        }

        public Experience(IHasExperience entity, ISignalBus signalBus, float baseRequired, int startingLevel = 1)
        {
            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.signalBus = signalBus;
            this.baseRequired = Mathf.Max(0f, baseRequired);
            this.startingLevel = Mathf.Max(1, startingLevel);

            this.level = this.startingLevel;
            this.current = new Stat
            {
                Base = 0f,
            };
            this.required = new Stat
            {
                Base = this.CalculateRequired(this.level),
            };

            this.required.Changed += this.OnRequiredChanged;
        }

        /// <summary>
        /// Level reached after <paramref name="cumulativeXp"/>, using the same
        /// <c>required = baseRequired * level</c> step as a live <see cref="Experience"/>.
        /// </summary>
        public static int LevelAfterXp(float cumulativeXp, float baseRequired, int startingLevel = 1)
        {
            var level = Mathf.Max(1, startingLevel);
            var step = Mathf.Max(0f, baseRequired);
            var remaining = cumulativeXp > 0f ? cumulativeXp : 0f;
            var required = RequiredForLevel(step, level);
            while (required > 0f && remaining >= required)
            {
                remaining -= required;
                level++;
                required = RequiredForLevel(step, level);
            }

            return level;
        }

        public void Gain(IExperienceSource source, float amount)
        {
            this.Gain(source, amount, null);
        }

        public void Gain(IExperienceSource source, float amount, Vector3? origin)
        {
            if (amount <= 0f)
            {
                return;
            }

            var multiplier = this.getXpMultiplier?.Invoke() ?? 1f;
            amount *= Mathf.Max(0f, multiplier);
            if (amount <= 0f)
            {
                return;
            }

            this.current.Base += amount;

            var signal = new ExperienceGainedSignal
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
                Origin = origin,
            };

            this.signalBus?.Publish(signal);
            this.ProcessLevelUps();
        }

        public void Reset()
        {
            this.level = this.startingLevel;
            this.current.Base = 0f;
            this.RefreshRequired();

            var signal = new ExperienceResetSignal
            {
                Target = this.entity,
            };

            this.signalBus?.Publish(signal);
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.required.Changed -= this.OnRequiredChanged;
        }

        private void OnRequiredChanged()
        {
            this.ProcessLevelUps();
        }

        private void ProcessLevelUps()
        {
            if (this.isProcessingLevelUps)
            {
                return;
            }

            this.isProcessingLevelUps = true;

            try
            {
                while (this.required.Value > 0f && this.current.Base >= this.required.Value)
                {
                    this.current.Base -= this.required.Value;

                    var previousLevel = this.level;
                    this.level++;
                    this.RefreshRequired();

                    var signal = new LevelUpSignal
                    {
                        Target = this.entity,
                        PreviousLevel = previousLevel,
                        NewLevel = this.level,
                    };

                    this.signalBus?.Publish(signal);
                }
            }
            finally
            {
                this.isProcessingLevelUps = false;
            }
        }

        private void RefreshRequired()
        {
            this.required.Base = this.CalculateRequired(this.level);
        }

        private float CalculateRequired(int forLevel)
        {
            return RequiredForLevel(this.baseRequired, forLevel);
        }

        private static float RequiredForLevel(float baseRequired, int level)
        {
            return baseRequired * level;
        }
    }
}
