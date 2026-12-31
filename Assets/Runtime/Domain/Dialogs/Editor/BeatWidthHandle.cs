using System.Reflection;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    /// <summary>
    /// Context nodes in this editor have no size of their own. The handle writes the beat's Width
    /// option and applies it to the view.
    /// </summary>
    [InitializeOnLoad]
    internal static class BeatWidthHandle
    {
        private const string HandleName = "beat-width-handle";

        private const string ContextClass = "ge-context-node";

        private static int tick;

        static BeatWidthHandle()
        {
            EditorApplication.update += OnUpdate;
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
                var root = windows[i] != null ? windows[i].rootVisualElement : null;
                if (root == null)
                {
                    continue;
                }

                root.Query<VisualElement>(className: ContextClass).ForEach(Attach);
            }
        }

        private static void Attach(VisualElement beatElement)
        {
            var beat = ResolveBeat(beatElement);
            if (beatElement == null || beat == null)
            {
                return;
            }

            beat.ApplyTitle();

            var handle = beatElement.Q<WidthDragHandle>(HandleName);
            if (handle == null)
            {
                handle = new WidthDragHandle(beatElement);
                beatElement.Add(handle);
            }

            handle.BringToFront();
            if (handle.Dragging)
            {
                return;
            }

            var width = BeatWidth.Read(ResolveBeat(beatElement));
            var current = beatElement.style.width;
            var pixels = current.keyword == StyleKeyword.Undefined ? float.NaN : current.value.value;
            if (float.IsNaN(pixels) || Mathf.Abs(pixels - width) > 0.5f)
            {
                Apply(beatElement, width);
            }
        }

        private static void Apply(VisualElement beatElement, float width)
        {
            beatElement.style.minWidth = BeatWidth.Min;
            beatElement.style.width = width;
        }

        private static BeatNode ResolveBeat(VisualElement beatElement)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var model = beatElement.GetType().GetProperty("Model", flags)?.GetValue(beatElement);
            var node = model?.GetType().GetProperty("Node", flags)?.GetValue(model);
            return node as BeatNode;
        }

        private static float PanelScale(VisualElement element)
        {
            var width = element.layout.width;
            if (width < 1f)
            {
                return 1f;
            }

            var world = element.LocalToWorld(new Vector2(width, 0f)).x - element.LocalToWorld(Vector2.zero).x;
            if (Mathf.Abs(world) < 0.01f)
            {
                return 1f;
            }

            return world / width;
        }

        private sealed class WidthDragHandle : VisualElement
        {
            private readonly VisualElement beatElement;
            private float startWidth;
            private float startPanelX;

            public WidthDragHandle(VisualElement beatElement)
            {
                this.beatElement = beatElement;
                this.name = HandleName;
                this.tooltip = "Drag to resize the beat.";
                this.pickingMode = PickingMode.Position;
                this.AddToClassList(HandleName);
                this.RegisterCallback<PointerDownEvent>(this.OnDown);
                this.RegisterCallback<PointerMoveEvent>(this.OnMove);
                this.RegisterCallback<PointerUpEvent>(this.OnUp);
                this.RegisterCallback<PointerCancelEvent>(this.OnCancel);
            }

            public bool Dragging { get; private set; }

            private void OnDown(PointerDownEvent evt)
            {
                if (evt.button != 0)
                {
                    return;
                }

                evt.StopImmediatePropagation();
                this.CapturePointer(evt.pointerId);
                this.Dragging = true;
                this.startPanelX = evt.position.x;
                this.startWidth = this.beatElement.resolvedStyle.width;
                if (float.IsNaN(this.startWidth) || this.startWidth < 1f)
                {
                    this.startWidth = BeatWidth.Read(ResolveBeat(this.beatElement));
                }
            }

            private void OnMove(PointerMoveEvent evt)
            {
                if (!this.Dragging || !this.HasPointerCapture(evt.pointerId))
                {
                    return;
                }

                evt.StopImmediatePropagation();
                var scale = PanelScale(this.beatElement);
                var width = BeatWidth.Clamp(this.startWidth + ((evt.position.x - this.startPanelX) / scale));
                Apply(this.beatElement, width);
            }

            private void OnUp(PointerUpEvent evt)
            {
                if (!this.Dragging)
                {
                    return;
                }

                evt.StopImmediatePropagation();
                this.Finish(evt.pointerId, evt.position.x);
            }

            private void OnCancel(PointerCancelEvent evt)
            {
                if (!this.Dragging)
                {
                    return;
                }

                this.Finish(evt.pointerId, this.startPanelX);
            }

            private void Finish(int pointerId, float panelX)
            {
                if (this.HasPointerCapture(pointerId))
                {
                    this.ReleasePointer(pointerId);
                }

                this.Dragging = false;
                var scale = PanelScale(this.beatElement);
                var width = BeatWidth.Clamp(this.startWidth + ((panelX - this.startPanelX) / scale));
                Apply(this.beatElement, width);
                var beat = ResolveBeat(this.beatElement);
                if (beat != null)
                {
                    BeatWidth.Commit(beat, width);
                }
            }
        }
    }
}
