using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using Unity.GraphToolkit.Editor;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    [Serializable]
    [Node("Conversation", null, "Start")]
    public sealed class StartNode : Node
    {
        public override void OnEnable()
        {
            base.OnEnable();
            ConversationStart.Lock(this);
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
        }
    }

    [Serializable]
    [Node("Conversation", null, "Beat", "Assets/Runtime/Content/Dialogs/Editor/ConversationBeat.uss")]
    public sealed class BeatNode : ContextNode
    {
        public override void OnEnable()
        {
            base.OnEnable();
            this.ApplyTitle();
        }

        public void ApplyTitle()
        {
            var option = this.GetNodeOptionByName(ConversationPorts.Name);
            if (option == null)
            {
                return;
            }

            var name = ConversationGraphWalk.Text(this, ConversationPorts.Name).Trim();
            var title = (this.Title ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name))
            {
                if (!string.IsNullOrEmpty(title) && !string.Equals(title, "Beat", StringComparison.Ordinal))
                {
                    option.TrySetValue(title);
                    return;
                }

                if (!string.Equals(title, "Beat", StringComparison.Ordinal))
                {
                    this.Title = "Beat";
                }

                return;
            }

            if (!string.Equals(title, name, StringComparison.Ordinal))
            {
                this.Title = name;
            }
        }

        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<string>(ConversationPorts.Name)
                .WithDisplayName("Name")
                .WithDefaultValue(string.Empty)
                .WithTooltip("Shown on this node only. The player never sees it.")
                .Delayed();
            context.AddOption<Speaker>(ConversationPorts.Speaker)
                .WithDisplayName("Speaker")
                .WithTooltip("Who is speaking. Assign a Speaker asset.");
            context.AddOption<string>(ConversationPorts.Line)
                .WithDisplayName("Line")
                .WithDefaultValue(string.Empty)
                .WithTooltip("What they say. Shown as dialogue.")
                .AsTextArea(3, 8)
                .Delayed();
            context.AddOption<string>(ConversationPorts.Verb)
                .WithDisplayName("Verb")
                .WithDefaultValue(string.Empty)
                .WithTooltip("What they do. Shown apart from the spoken line.")
                .AsTextArea(2, 6)
                .Delayed();
            context.AddOption<float>(ConversationPorts.Width)
                .WithDisplayName("Width")
                .WithDefaultValue(BeatWidth.Default)
                .WithTooltip("Width of this beat, in pixels. Drag the right edge to resize.")
                .ShowInInspectorOnly();
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddInputPort(ConversationPorts.In).WithCapacity(PortCapacity.Multi).Build();
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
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
    [Node("Conversation", null, "Invoke", "Assets/Runtime/Content/Dialogs/Editor/ConversationInvoke.uss")]
    public sealed class InvokeNode : Node
    {
        public const float MinWidth = 640f;

        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<UnityEvent>(ConversationPorts.Invoke)
                .WithDisplayName("Invoke")
                .WithTooltip("Calls these methods, then follows Next. One Invoke can call more than one method. Leave Next unwired to end the conversation.")
                .WithDefaultValue(new UnityEvent());
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            context.AddInputPort(ConversationPorts.In).WithCapacity(PortCapacity.Multi).Build();
            context.AddOutputPort(ConversationPorts.Next).WithCapacity(PortCapacity.Single).Build();
        }
    }
}
