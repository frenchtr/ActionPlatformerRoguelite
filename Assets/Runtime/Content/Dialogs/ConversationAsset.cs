using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs
{
    /// <summary>
    /// Compiled conversation. The graph importer writes this as the main object of a <c>.conversation</c> file.
    /// </summary>
    public sealed class ConversationAsset : ScriptableObject
    {
        [SerializeField]
        private Hash128 graphId;

        [SerializeField]
        private int startIndex = ConversationNode.None;

        [SerializeField]
        private ConversationNode[] nodes = System.Array.Empty<ConversationNode>();

        public Hash128 GraphId => this.graphId;

        public int StartIndex => this.startIndex;

        public int NodeCount => this.nodes != null ? this.nodes.Length : 0;

        public bool TryGetNode(int index, out ConversationNode node)
        {
            if (this.nodes == null || index < 0 || index >= this.nodes.Length || this.nodes[index] == null)
            {
                node = null;
                return false;
            }

            node = this.nodes[index];
            return true;
        }

        public void SetCompiled(Hash128 graphId, int startIndex, ConversationNode[] nodes)
        {
            this.graphId = graphId;
            this.startIndex = startIndex;
            this.nodes = nodes ?? System.Array.Empty<ConversationNode>();
        }
    }
}
