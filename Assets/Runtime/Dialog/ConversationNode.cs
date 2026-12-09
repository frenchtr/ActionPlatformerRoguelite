using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog
{
    [Serializable]
    public sealed class ConversationNode
    {
        public const int None = -1;

        [SerializeField]
        private ConversationNodeKind kind;

        [SerializeField]
        private Hash128 id;

        [SerializeField]
        private string speaker = string.Empty;

        [SerializeField]
        private string line = string.Empty;

        [SerializeField]
        private string label = string.Empty;

        [SerializeField]
        private string reply = string.Empty;

        [SerializeField]
        private int[] choiceIndices = Array.Empty<int>();

        [SerializeField]
        private int next = None;

        [SerializeField]
        private OfferingKind offeringKind;

        [SerializeField]
        private ScriptableObject specificOffering;

        public ConversationNodeKind Kind => this.kind;

        public Hash128 Id => this.id;

        public string Speaker => this.speaker ?? string.Empty;

        public string Line => this.line ?? string.Empty;

        public string Label => this.label ?? string.Empty;

        public string Reply => this.reply ?? string.Empty;

        public int[] ChoiceIndices => this.choiceIndices ?? Array.Empty<int>();

        public int Next => this.next;

        public OfferingKind OfferingKind => this.offeringKind;

        public ScriptableObject SpecificOffering => this.specificOffering;

        public static ConversationNode Beat(Hash128 id, string speaker, string line, int[] choiceIndices)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.Beat,
                id = id,
                speaker = speaker ?? string.Empty,
                line = line ?? string.Empty,
                choiceIndices = choiceIndices ?? Array.Empty<int>(),
            };
        }

        public static ConversationNode Choice(Hash128 id, string label, string reply, int next)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.Choice,
                id = id,
                label = label ?? string.Empty,
                reply = reply ?? string.Empty,
                next = next,
            };
        }

        public static ConversationNode Effect(
            Hash128 id,
            OfferingKind offeringKind,
            ScriptableObject specificOffering,
            int next)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.Effect,
                id = id,
                offeringKind = offeringKind,
                specificOffering = specificOffering,
                next = next,
            };
        }

        public static ConversationNode End(Hash128 id)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.End,
                id = id,
            };
        }
    }
}
