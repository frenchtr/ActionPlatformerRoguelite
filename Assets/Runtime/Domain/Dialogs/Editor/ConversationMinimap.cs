using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    /// <summary>
    /// Dragging the conversation minimap pans the camera. A toolbar that is already
    /// docked does not also stay up as a floating copy.
    /// </summary>
    [InitializeOnLoad]
    public static class ConversationMinimap
    {
        private const string HookedClass = "conversation-minimap-pan";

        private const BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private static readonly string[] ToolbarIds =
        {
            "gtf-panel-toggles-toolbar",
            "gtf-asset-management",
            "gtf-options",
            "gtf-breadcrumbs",
            "gtf-error-notifications",
        };

        private static int tick;

        private static Type graphViewType;

        private static Type miniMapType;

        static ConversationMinimap()
        {
            EditorApplication.update += OnUpdate;
        }

        public static bool TryGraphPoint(Rect graphContent, Rect minimapContent, Vector2 local, out Vector2 graphPoint)
        {
            graphPoint = default;
            if (minimapContent.width < 1f
                || minimapContent.height < 1f
                || graphContent.width < 1f
                || graphContent.height < 1f)
            {
                return false;
            }

            var scaleX = minimapContent.width / graphContent.width;
            var scaleY = minimapContent.height / graphContent.height;
            graphPoint = new Vector2(
                graphContent.xMin + ((local.x - minimapContent.xMin) / scaleX),
                graphContent.yMin + ((local.y - minimapContent.yMin) / scaleY));
            return true;
        }

        public static Vector3 PanToCenter(Vector2 viewSize, Vector3 zoom, Vector2 graphPoint)
        {
            return new Vector3(
                (viewSize.x * 0.5f) - (graphPoint.x * zoom.x),
                (viewSize.y * 0.5f) - (graphPoint.y * zoom.y),
                0f);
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

                Hook(window.rootVisualElement);
                HideDuplicateToolbars(window);
            }
        }

        private static void Hook(VisualElement root)
        {
            root?.Query(className: "ge-minimap").ForEach(minimap =>
            {
                if (minimap.ClassListContains(HookedClass))
                {
                    return;
                }

                minimap.AddToClassList(HookedClass);
                var drag = new Drag();
                minimap.RegisterCallback<PointerDownEvent>(evt => OnPointerDown(minimap, drag, evt), TrickleDown.TrickleDown);
                minimap.RegisterCallback<PointerMoveEvent>(evt => OnPointerMove(minimap, drag, evt), TrickleDown.TrickleDown);
                minimap.RegisterCallback<PointerUpEvent>(evt => OnPointerUp(minimap, drag, evt), TrickleDown.TrickleDown);
                minimap.RegisterCallback<MouseDownEvent>(evt => OnMouseDown(minimap, evt), TrickleDown.TrickleDown);
            });
        }

        private static void OnPointerDown(VisualElement minimap, Drag drag, PointerDownEvent evt)
        {
            if (evt.button != 0 || IsTitle(minimap, evt.localPosition))
            {
                return;
            }

            drag.PointerId = evt.pointerId;
            drag.Active = true;
            minimap.CapturePointer(evt.pointerId);
            Pan(minimap, evt.localPosition);
            evt.StopImmediatePropagation();
        }

        private static void OnPointerMove(VisualElement minimap, Drag drag, PointerMoveEvent evt)
        {
            if (!drag.Active || evt.pointerId != drag.PointerId)
            {
                return;
            }

            Pan(minimap, evt.localPosition);
            evt.StopImmediatePropagation();
        }

        private static void OnPointerUp(VisualElement minimap, Drag drag, PointerUpEvent evt)
        {
            if (!drag.Active || evt.pointerId != drag.PointerId)
            {
                return;
            }

            drag.Active = false;
            minimap.ReleasePointer(evt.pointerId);
            evt.StopImmediatePropagation();
        }

        private static void OnMouseDown(VisualElement minimap, MouseDownEvent evt)
        {
            if (evt.button != 0 || IsTitle(minimap, evt.localMousePosition))
            {
                return;
            }

            evt.StopImmediatePropagation();
        }

        private static bool IsTitle(VisualElement minimap, Vector2 local)
        {
            miniMapType ??= minimap.GetType();
            var offset = miniMapType.GetProperty("TitleBarOffset", Flags)?.GetValue(minimap);
            return offset is int title && local.y < title;
        }

        private static void Pan(VisualElement minimap, Vector2 local)
        {
            try
            {
                miniMapType ??= minimap.GetType();
                graphViewType ??= miniMapType.Assembly.GetType("Unity.GraphToolkit.Editor.GraphView");
                var graphView = miniMapType.GetProperty("GraphView", Flags)?.GetValue(minimap);
                if (graphView == null || graphViewType == null || graphView is not VisualElement view)
                {
                    return;
                }

                if (graphViewType.GetMethod("CalculateRectToFitAll", Flags)?.Invoke(graphView, null) is not Rect graphContent)
                {
                    return;
                }

                miniMapType.GetMethod("CalculateRects", Flags)?.Invoke(minimap, null);
                if (miniMapType.GetField("m_ContentRect", Flags)?.GetValue(minimap) is not Rect minimapContent)
                {
                    return;
                }

                if (!TryGraphPoint(graphContent, minimapContent, local, out var graphPoint))
                {
                    return;
                }

                var content = graphViewType.GetProperty("ContentViewContainer", Flags)?.GetValue(graphView) as VisualElement;
                var zoom = content != null ? content.resolvedStyle.scale.value : Vector3.one;
                if (zoom.x < 0.01f || zoom.y < 0.01f)
                {
                    zoom = Vector3.one;
                }

                var pan = PanToCenter(view.layout.size, zoom, graphPoint);
                graphViewType.GetMethod("UpdateViewTransform", Flags)?.Invoke(graphView, new object[] { pan, zoom });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Conversation] The minimap could not pan. {exception.Message}");
            }
        }

        private static void HideDuplicateToolbars(EditorWindow window)
        {
            var canvas = window.overlayCanvas;
            var root = window.rootVisualElement;
            if (canvas == null || root == null)
            {
                return;
            }

            foreach (var overlay in canvas.overlays)
            {
                if (overlay == null
                    || !overlay.displayed
                    || !overlay.floating
                    || overlay.rootVisualElement == null
                    || System.Array.IndexOf(ToolbarIds, overlay.id) < 0)
                {
                    continue;
                }

                if (HasDockedCopy(root, overlay.rootVisualElement))
                {
                    overlay.displayed = false;
                }
            }
        }

        private static bool HasDockedCopy(VisualElement windowRoot, VisualElement floatingRoot)
        {
            var types = new HashSet<Type>();
            floatingRoot.Query<VisualElement>().ForEach(element =>
            {
                if (IsToolbarControl(element))
                {
                    types.Add(element.GetType());
                }
            });

            if (types.Count == 0)
            {
                return false;
            }

            var found = false;
            windowRoot.Query<VisualElement>().ForEach(element =>
            {
                if (!found && types.Contains(element.GetType()) && !floatingRoot.Contains(element))
                {
                    found = true;
                }
            });

            return found;
        }

        private static bool IsToolbarControl(VisualElement element)
        {
            var type = element?.GetType();
            if (type == null || type.Namespace != "Unity.GraphToolkit.Editor")
            {
                return false;
            }

            return typeof(EditorToolbarButton).IsAssignableFrom(type)
                || typeof(EditorToolbarToggle).IsAssignableFrom(type);
        }

        private sealed class Drag
        {
            public bool Active;

            public int PointerId;
        }
    }
}
