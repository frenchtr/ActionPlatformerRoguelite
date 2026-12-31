using System.Reflection;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    public static class BeatWidth
    {
        public const float Default = 560f;

        public const float Min = 280f;

        public const float Max = 1200f;

        public static float Clamp(float width)
        {
            if (float.IsNaN(width) || width <= 0f)
            {
                return Default;
            }

            return Mathf.Clamp(width, Min, Max);
        }

        public static float Read(BeatNode beat)
        {
            if (beat != null
                && beat.GetNodeOptionByName(ConversationPorts.Width) is { } option
                && option.TryGetValue(out float width))
            {
                return Clamp(width);
            }

            return Default;
        }

        public static void Commit(BeatNode beat, float width)
        {
            if (beat?.Graph == null)
            {
                return;
            }

            var option = beat.GetNodeOptionByName(ConversationPorts.Width);
            if (option == null)
            {
                return;
            }

            width = Clamp(width);
            beat.Graph.UndoBeginRecordGraph("Resize Beat");
            try
            {
                option.TrySetValue(width);
                MarkDirty(beat.Graph);
            }
            finally
            {
                beat.Graph.UndoEndRecordGraph();
            }
        }

        private static void MarkDirty(Graph graph)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var implementation = graph.GetType().GetField("m_Implementation", flags)?.GetValue(graph);
            if (implementation?.GetType().GetProperty("GraphObject", flags)?.GetValue(implementation) is Object graphObject)
            {
                EditorUtility.SetDirty(graphObject);
            }
        }
    }
}
