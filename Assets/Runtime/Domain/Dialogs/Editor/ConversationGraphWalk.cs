using System.Collections.Generic;
using Unity.GraphToolkit.Editor;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    internal static class ConversationGraphWalk
    {
        public static INode Next(Node node)
        {
            return node?.GetOutputPortByName(ConversationPorts.Next)?.FirstConnectedPort?.GetNode();
        }

        public static string Text(Node node, string optionName)
        {
            return TryGet(node, optionName, out string value) ? value ?? string.Empty : string.Empty;
        }

        public static bool TryGet<T>(Node node, string optionName, out T value)
        {
            value = default;
            var option = node?.GetNodeOptionByName(optionName);
            return option != null && option.TryGetValue(out value);
        }

        public static List<ChoiceNode> Choices(BeatNode beat)
        {
            var choices = new List<ChoiceNode>();
            if (beat == null)
            {
                return choices;
            }

            foreach (var block in beat.BlockNodes)
            {
                if (block is ChoiceNode choice)
                {
                    choices.Add(choice);
                }
            }

            choices.Sort((a, b) => a.Index.CompareTo(b.Index));
            return choices;
        }
    }
}
