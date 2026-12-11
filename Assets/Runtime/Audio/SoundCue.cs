using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Identity callers hold when requesting playback. Prefer an Audio Random Container asset
    /// on <see cref="Resource"/> so clip pick, pitch, and volume scatter stay in content.
    /// The concrete container type is not publicly scriptable in this Editor line, so the field
    /// is typed as <see cref="AudioResource"/>. Until an ARC is authored, optional
    /// <see cref="Variants"/> provide a code-side take pool with last-take avoidance.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        [SerializeField]
        private AudioBus bus = AudioBus.Sfx;

        [SerializeField]
        [Tooltip("Authored level in dB, applied on top of the play volume. Clip cues use this; container cues keep their level on the container.")]
        private float volumeDb;

        [SerializeField]
        private AudioResource resource;

        [SerializeField]
        [Tooltip("Sibling AudioClip takes used when Resource is a single clip (or null). Ignored when Resource is an Audio Random Container.")]
        private AudioClip[] variants = Array.Empty<AudioClip>();

        [SerializeField]
        [Min(1)]
        private int voiceCap = 8;

        [SerializeField]
        [Min(0f)]
        private float minInterval;

        [NonSerialized]
        private int lastPoolIndex = -1;

        public AudioBus Bus => this.bus;

        /// <summary>
        /// Authored trim in decibels. Zero leaves the play volume unchanged.
        /// </summary>
        public float VolumeDb => this.volumeDb;

        public AudioResource Resource => this.resource;

        /// <summary>
        /// Authored sibling takes. Empty when variation is owned by an ARC on <see cref="Resource"/>.
        /// </summary>
        public IReadOnlyList<AudioClip> Variants => this.variants;

        public int VoiceCap => this.voiceCap;

        public float MinInterval => this.minInterval;

        /// <summary>
        /// Resolves what <see cref="AudioService"/> should play for this request.
        /// ARC (non-clip) resources win; otherwise picks from the clip pool with last-take avoidance.
        /// </summary>
        public AudioResource ResolvePlayResource()
        {
            if (this.resource != null && this.resource is not AudioClip)
            {
                return this.resource;
            }

            var pool = this.BuildClipPool();
            if (pool.Count == 0)
            {
                return this.resource;
            }

            if (pool.Count == 1)
            {
                this.lastPoolIndex = 0;
                return pool[0];
            }

            var index = UnityEngine.Random.Range(0, pool.Count);
            if (index == this.lastPoolIndex)
            {
                index = (index + 1) % pool.Count;
            }

            this.lastPoolIndex = index;
            return pool[index];
        }

        /// <summary>
        /// Distinct clip GUIDs (or instance ids) in the authored pool. Used by tests to lock
        /// player/enemy disjointness and minimum take counts.
        /// </summary>
        public List<AudioClip> CollectClipPool()
        {
            return this.BuildClipPool();
        }

        private List<AudioClip> BuildClipPool()
        {
            var pool = new List<AudioClip>(1 + (this.variants?.Length ?? 0));
            if (this.resource is AudioClip primary && primary != null)
            {
                pool.Add(primary);
            }

            if (this.variants == null)
            {
                return pool;
            }

            for (var i = 0; i < this.variants.Length; i++)
            {
                var clip = this.variants[i];
                if (clip == null)
                {
                    continue;
                }

                var exists = false;
                for (var j = 0; j < pool.Count; j++)
                {
                    if (ReferenceEquals(pool[j], clip))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    pool.Add(clip);
                }
            }

            return pool;
        }
    }
}
