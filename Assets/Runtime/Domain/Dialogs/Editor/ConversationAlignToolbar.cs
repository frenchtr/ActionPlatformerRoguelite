using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    [InitializeOnLoad]
    internal static class ConversationAlignToolbar
    {
        private const string HookedClass = "conversation-align-keys";

        private static int tick;

        static ConversationAlignToolbar()
        {
            EditorApplication.update += OnUpdate;
        }

        internal static void Run(EditorWindow window, bool all)
        {
            if (window is not IGraphWindow graphWindow || graphWindow.Graph is not ConversationGraph graph)
            {
                return;
            }

            var roots = SelectionOrStart(window, graph);
            if (roots.Count == 0)
            {
                return;
            }

            ConversationAlign.Align(
                graph,
                roots,
                all,
                Sizes(window),
                all ? "Align All" : "Align Children");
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
                var window = windows[i];
                if (window is not IGraphWindow graphWindow || graphWindow.Graph is not ConversationGraph)
                {
                    continue;
                }

                var root = window.rootVisualElement;
                if (root == null || root.ClassListContains(HookedClass))
                {
                    continue;
                }

                root.AddToClassList(HookedClass);
                root.RegisterCallback<KeyDownEvent>(evt => OnKey(window, evt));
            }
        }

        private static void OnKey(EditorWindow window, KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.A || evt.actionKey || evt.altKey || IsTyping(evt))
            {
                return;
            }

            if (window is not IGraphWindow graphWindow || graphWindow.Graph is not ConversationGraph)
            {
                return;
            }

            evt.StopPropagation();
            Run(window, evt.shiftKey);
        }

        private static bool IsTyping(KeyDownEvent evt)
        {
            if (GUIUtility.keyboardControl != 0)
            {
                return true;
            }

            var current = evt.target as VisualElement;
            while (current != null)
            {
                if (current is TextField or IntegerField or FloatField or DoubleField or LongField)
                {
                    return true;
                }

                var name = current.GetType().Name;
                if (name.Contains("TextInput") || name.Contains("IMGUI"))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static List<Node> SelectionOrStart(EditorWindow window, ConversationGraph graph)
        {
            var roots = new List<Node>();
            var seen = new HashSet<Node>();
            window.rootVisualElement?.Query<VisualElement>().ForEach(element =>
            {
                if (!IsSelected(element))
                {
                    return;
                }

                var node = Resolve(element);
                if (node == null || node.Graph != graph || !seen.Add(node))
                {
                    return;
                }

                if (node is ChoiceNode or StartNode or BeatNode or InvokeNode)
                {
                    roots.Add(node);
                }
            });

            if (roots.Count > 0)
            {
                return roots;
            }

            foreach (var node in graph.GetNodes())
            {
                if (node is StartNode start)
                {
                    roots.Add(start);
                    break;
                }
            }

            return roots;
        }

        private static Func<Node, Vector2> Sizes(EditorWindow window)
        {
            var measured = new Dictionary<Node, Vector2>();
            window.rootVisualElement?.Query<VisualElement>().ForEach(element =>
            {
                var node = Resolve(element);
                if (node == null)
                {
                    return;
                }

                var width = element.layout.width;
                var height = element.layout.height;
                if (width > 1f && height > 1f)
                {
                    measured[node] = new Vector2(width, height);
                }
            });

            return node =>
            {
                if (node != null && measured.TryGetValue(node, out var size))
                {
                    return size;
                }

                return ConversationAlign.DefaultSize(node);
            };
        }

        private static bool IsSelected(VisualElement element)
        {
            if (element == null)
            {
                return false;
            }

            foreach (var className in element.GetClasses())
            {
                if (className.EndsWith("--selected", System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static Node Resolve(VisualElement element)
        {
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic;
            var model = element.GetType().GetProperty("Model", flags)?.GetValue(element);
            return model?.GetType().GetProperty("Node", flags)?.GetValue(model) as Node;
        }
    }

    [GraphToolbarElement("Conversation/AlignChildren", typeof(ConversationGraph), 500)]
    public sealed class ConversationAlignChildrenButton : EditorToolbarButton, IAccessContainerWindow
    {
        public EditorWindow containerWindow { get; set; }

        public ConversationAlignChildrenButton()
        {
            text = "Align Children";
            tooltip = "Place the next nodes in a column to the right. Uses the selection, or Start. Shortcut: A";
            clicked += () => ConversationAlignToolbar.Run(this.containerWindow, false);
        }
    }

    [GraphToolbarElement("Conversation/AlignAll", typeof(ConversationGraph), 510)]
    public sealed class ConversationAlignAllButton : EditorToolbarButton, IAccessContainerWindow
    {
        public EditorWindow containerWindow { get; set; }

        public ConversationAlignAllButton()
        {
            text = "Align All";
            tooltip = "Lay out every downstream node in columns. Uses the selection, or Start. Shortcut: Shift+A";
            clicked += () => ConversationAlignToolbar.Run(this.containerWindow, true);
        }
    }
}
