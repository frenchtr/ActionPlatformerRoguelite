using System;
using UnityEngine;
using UnityEngine.Events;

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
        private Speaker speaker;

        [SerializeField]
        private string line = string.Empty;

        [SerializeField]
        private string verb = string.Empty;

        [SerializeField]
        private string label = string.Empty;

        [SerializeField]
        private string reply = string.Empty;

        [SerializeField]
        private int[] choiceIndices = Array.Empty<int>();

        [SerializeField]
        private int next = None;

        [SerializeField]
        private UnityEvent action = new UnityEvent();

        public ConversationNodeKind Kind => this.kind;

        public Hash128 Id => this.id;

        public Speaker Speaker => this.speaker;

        public string Line => this.line ?? string.Empty;

        public string Verb => this.verb ?? string.Empty;

        public string Label => this.label ?? string.Empty;

        public string Reply => this.reply ?? string.Empty;

        public int[] ChoiceIndices => this.choiceIndices ?? Array.Empty<int>();

        public int Next => this.next;

        public UnityEvent Action => this.action;

        public static ConversationNode Beat(
            Hash128 id,
            Speaker speaker,
            string line,
            string verb,
            int[] choiceIndices,
            int continuation = None)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.Beat,
                id = id,
                speaker = speaker,
                line = line ?? string.Empty,
                verb = verb ?? string.Empty,
                choiceIndices = choiceIndices ?? Array.Empty<int>(),
                next = continuation,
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

        public static ConversationNode Invoke(Hash128 id, UnityEvent action, int next)
        {
            return new ConversationNode
            {
                kind = ConversationNodeKind.Invoke,
                id = id,
                action = action ?? new UnityEvent(),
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
