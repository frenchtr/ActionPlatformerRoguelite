using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using Unity.GraphToolkit.Editor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    [ScriptedImporter(2, ConversationGraph.AssetExtension)]
    public sealed class ConversationGraphImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var graph = GraphDatabase.LoadGraphForImporter<ConversationGraph>(ctx.assetPath);
            if (graph == null)
            {
                Debug.LogError($"Failed to load conversation graph: {ctx.assetPath}");
                return;
            }

            ConversationAsset runtime;
            if (!HasAnyNode(graph))
            {
                runtime = ScriptableObject.CreateInstance<ConversationAsset>();
                runtime.SetCompiled(graph.ID, ConversationNode.None, System.Array.Empty<ConversationNode>());
            }
            else if (!ConversationCompiler.TryCompile(graph, out runtime, out var error))
            {
                Debug.LogError($"Conversation graph did not compile: {ctx.assetPath}. {error}");
                runtime = ScriptableObject.CreateInstance<ConversationAsset>();
                runtime.SetCompiled(graph.ID, ConversationNode.None, System.Array.Empty<ConversationNode>());
            }

            runtime.name = System.IO.Path.GetFileNameWithoutExtension(ctx.assetPath);
            ctx.AddObjectToAsset("Runtime", runtime);
            ctx.SetMainObject(runtime);
        }

        private static bool HasAnyNode(ConversationGraph graph)
        {
            foreach (var _ in graph.GetNodes())
            {
                return true;
            }

            return false;
        }
    }
}
