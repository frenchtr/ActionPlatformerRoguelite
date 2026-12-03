using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Indexes all <see cref="IAIVerb"/> components on this entity and its children by <see cref="AIVerbTag"/>
    /// for O(1) lookup, with optional per-phase allowed-verb filtering.
    /// </summary>
    public sealed class AIVerbRegistry : MonoBehaviour
    {
        [Serializable]
        public struct PhaseVerbMask
        {
            public CombatPhase Phase;
            public AIVerbTag[] AllowedVerbs;
        }

        [SerializeField]
        private CombatPhaseSensor phaseSensor;

        [SerializeField]
        private PhaseVerbMask[] phaseVerbMasks = Array.Empty<PhaseVerbMask>();

        private readonly Dictionary<AIVerbTag, IAIVerb> verbsByTag = new();
        private bool indexed;

        public IReadOnlyDictionary<AIVerbTag, IAIVerb> VerbsByTag
        {
            get
            {
                this.EnsureIndexed();
                return this.verbsByTag;
            }
        }

        private void Awake()
        {
            if (this.phaseSensor == null)
            {
                this.phaseSensor = this.GetComponent<CombatPhaseSensor>();
            }

            this.RebuildIndex();
        }

        public void RebuildIndex()
        {
            this.verbsByTag.Clear();
            var verbs = this.GetComponentsInChildren<IAIVerb>(includeInactive: true);
            for (var i = 0; i < verbs.Length; i++)
            {
                this.Register(verbs[i]);
            }

            this.indexed = true;
        }

        public void Register(IAIVerb verb)
        {
            if (verb == null || verb.VerbTag == null)
            {
                return;
            }

            this.verbsByTag[verb.VerbTag] = verb;
        }

        public void Unregister(IAIVerb verb)
        {
            if (verb == null || verb.VerbTag == null)
            {
                return;
            }

            if (this.verbsByTag.TryGetValue(verb.VerbTag, out var existing) && ReferenceEquals(existing, verb))
            {
                this.verbsByTag.Remove(verb.VerbTag);
            }
        }

        public bool HasVerb(AIVerbTag tag)
        {
            return this.TryGetVerb(tag, out _);
        }

        public bool TryGetVerb(AIVerbTag tag, out IAIVerb verb)
        {
            this.EnsureIndexed();

            if (tag == null || !this.verbsByTag.TryGetValue(tag, out verb) || verb == null)
            {
                verb = null;
                return false;
            }

            if (verb is Behaviour unityBehaviour && (!unityBehaviour || !unityBehaviour.isActiveAndEnabled))
            {
                verb = null;
                return false;
            }

            if (!this.IsAllowedInCurrentPhase(tag))
            {
                verb = null;
                return false;
            }

            return true;
        }

        private void EnsureIndexed()
        {
            if (!this.indexed)
            {
                if (this.phaseSensor == null)
                {
                    this.phaseSensor = this.GetComponent<CombatPhaseSensor>();
                }

                this.RebuildIndex();
            }
        }

        private bool IsAllowedInCurrentPhase(AIVerbTag tag)
        {
            if (this.phaseVerbMasks == null || this.phaseVerbMasks.Length == 0 || this.phaseSensor == null)
            {
                return true;
            }

            var currentPhase = this.phaseSensor.CurrentPhase;
            for (var i = 0; i < this.phaseVerbMasks.Length; i++)
            {
                var mask = this.phaseVerbMasks[i];
                if (mask.Phase != currentPhase)
                {
                    continue;
                }

                if (mask.AllowedVerbs == null || mask.AllowedVerbs.Length == 0)
                {
                    return true;
                }

                for (var j = 0; j < mask.AllowedVerbs.Length; j++)
                {
                    if (mask.AllowedVerbs[j] == tag)
                    {
                        return true;
                    }
                }

                return false;
            }

            return true;
        }
    }
}
