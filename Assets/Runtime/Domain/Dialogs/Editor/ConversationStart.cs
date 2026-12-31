using System.Reflection;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    /// <summary>
    /// Keeps the single Start node on an open conversation. It is created with the
    /// window and cannot be deleted or copied.
    /// </summary>
    [InitializeOnLoad]
    public static class ConversationStart
    {
        private const BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private static int tick;

        static ConversationStart()
        {
            EditorApplication.update += OnUpdate;
        }

        public static void Lock(Node node)
        {
            var implementation = Field(node?.GetType(), "m_Implementation")?.GetValue(node);
            if (implementation == null)
            {
                return;
            }

            var capabilities = implementation.GetType().Assembly.GetType("Unity.GraphToolkit.Editor.Capabilities");
            var set = implementation.GetType().GetMethod("SetCapability", Flags);
            if (capabilities == null || set == null)
            {
                return;
            }

            Clear(set, implementation, capabilities, "Deletable");
            Clear(set, implementation, capabilities, "Copiable");
        }

        public static bool IsDeletable(Node node)
        {
            var implementation = Field(node?.GetType(), "m_Implementation")?.GetValue(node);
            var method = implementation?.GetType().GetMethod("IsDeletable", Flags);
            return method != null && (bool)method.Invoke(implementation, null);
        }

        private static void OnUpdate()
        {
            if (UnityEngine.Application.isBatchMode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            tick++;
            if ((tick & 7) != 0)
            {
                return;
            }

            var windows = Resources.FindObjectsOfTypeAll<EditorWindow>();
            for (var i = 0; i < windows.Length; i++)
            {
                if (windows[i] is IGraphWindow graphWindow && graphWindow.Graph is ConversationGraph graph)
                {
                    Ensure(graph);
                }
            }
        }

        private static void Ensure(ConversationGraph graph)
        {
            StartNode existing = null;
            foreach (var node in graph.GetNodes())
            {
                if (node is StartNode start)
                {
                    existing = start;
                    break;
                }
            }

            if (existing != null)
            {
                Lock(existing);
                return;
            }

            graph.UndoBeginRecordGraph("Add Start");
            try
            {
                graph.AddNode(new StartNode { Position = Vector2.zero });
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
        }

        private static void Clear(MethodInfo set, object implementation, System.Type capabilities, string name)
        {
            var capability = capabilities.GetField(name, Flags)?.GetValue(null);
            if (capability != null)
            {
                set.Invoke(implementation, new[] { capability, false });
            }
        }

        private static FieldInfo Field(System.Type type, string name)
        {
            while (type != null)
            {
                var field = type.GetField(name, Flags | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }

                type = type.BaseType;
            }

            return null;
        }
    }
}
