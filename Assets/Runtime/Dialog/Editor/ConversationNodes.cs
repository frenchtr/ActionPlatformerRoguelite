using System;
using Unity.GraphToolkit.Editor;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialog
{
    [Serializable]
    [Node("Conversation", null, "Start")]
    public sealed class StartNode : Node
    {
        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
        }
    }

    [Serializable]
    [Node("Conversation", null, "Beat", "Assets/Runtime/Dialog/Editor/ConversationBeat.uss")]
    public sealed class BeatNode : ContextNode
    {
        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<string>(ConversationPorts.Speaker)
                .WithDisplayName("Speaker")
                .WithDefaultValue(string.Empty);
            context.AddOption<string>(ConversationPorts.Line)
                .WithDisplayName("Line")
                .WithDefaultValue(string.Empty)
                .AsTextArea(3, 8)
                .Delayed();
            context.AddOption<float>(ConversationPorts.Width)
                .WithDisplayName("Width")
                .WithDefaultValue(BeatWidth.Default)
                .WithTooltip("Width of this beat, in pixels. Drag the right edge to resize.");
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddInputPort(ConversationPorts.In).WithCapacity(PortCapacity.Multi).Build();
        }
    }

    [Serializable]
    [UseWithContext(typeof(BeatNode))]
    [Node("Conversation", null, "Choice")]
    public sealed class ChoiceNode : BlockNode
    {
        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<string>(ConversationPorts.Label)
                .WithDisplayName("Label")
                .WithDefaultValue(string.Empty)
                .AsTextArea(2, 4)
                .Delayed();
            context.AddOption<string>(ConversationPorts.Reply)
                .WithDisplayName("Reply")
                .WithDefaultValue(string.Empty)
                .AsTextArea(2, 6)
                .Delayed();
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
        }
    }

    [Serializable]
    [Node("Conversation", null, "Invoke")]
    public sealed class InvokeNode : Node
    {
        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<UnityEvent>(ConversationPorts.Invoke)
                .WithDisplayName("Invoke")
                .WithDefaultValue(new UnityEvent());
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddInputPort(ConversationPorts.In).WithCapacity(PortCapacity.Multi).Build();
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
        }
    }

    [Serializable]
    [Node("Conversation", null, "End")]
    public sealed class EndNode : Node
    {
        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddInputPort(ConversationPorts.In).WithCapacity(PortCapacity.Multi).Build();
        }
    }
}
