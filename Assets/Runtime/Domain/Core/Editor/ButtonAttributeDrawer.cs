using System;
using System.Collections.Generic;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Core
{
    public static class ButtonAttributeDrawer
    {
        private const BindingFlags MethodFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static VisualElement CreateButtons(IReadOnlyList<UnityEngine.Object> targets)
        {
            var root = new VisualElement
            {
                name = "button-attribute-buttons",
            };

            if (targets == null || targets.Count == 0 || targets[0] == null)
            {
                return root;
            }

            var methods = GetButtonMethods(targets[0].GetType());
            if (methods.Count == 0)
            {
                return root;
            }

            root.style.marginTop = 6f;

            foreach (var method in methods)
            {
                var attribute = method.GetCustomAttribute<ButtonAttribute>();
                var label = string.IsNullOrWhiteSpace(attribute.Label)
                    ? ObjectNames.NicifyVariableName(method.Name)
                    : attribute.Label;
                var canInvoke = method.GetParameters().Length == 0;
                var capturedMethod = method;
                var button = new Button(() => Invoke(capturedMethod, targets))
                {
                    text = label,
                    tooltip = canInvoke
                        ? label
                        : "Button methods must be parameterless.",
                };

                button.SetEnabled(canInvoke);
                root.Add(button);
            }

            return root;
        }

        public static void AppendButtons(VisualElement root, UnityEngine.Object[] targets)
        {
            if (root == null)
            {
                return;
            }

            root.Add(CreateButtons(targets));
        }

        private static List<MethodInfo> GetButtonMethods(Type type)
        {
            var methods = new List<MethodInfo>();
            var seen = new HashSet<string>();

            for (var current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                foreach (var method in current.GetMethods(MethodFlags))
                {
                    if (method.GetCustomAttribute<ButtonAttribute>() == null)
                    {
                        continue;
                    }

                    if (!seen.Add(method.ToString()))
                    {
                        continue;
                    }

                    methods.Add(method);
                }
            }

            return methods;
        }

        private static void Invoke(MethodInfo method, IReadOnlyList<UnityEngine.Object> targets)
        {
            if (method.IsStatic)
            {
                InvokeOn(method, null);
                return;
            }

            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null)
                {
                    continue;
                }

                Undo.RecordObject(target, method.Name);
                if (InvokeOn(method, target))
                {
                    EditorUtility.SetDirty(target);
                }
            }
        }

        private static bool InvokeOn(MethodInfo method, object target)
        {
            try
            {
                method.Invoke(target, null);
                return true;
            }
            catch (TargetInvocationException exception)
            {
                Debug.LogException(exception.InnerException ?? exception, target as UnityEngine.Object);
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, target as UnityEngine.Object);
                return false;
            }
        }
    }

    [CustomEditor(typeof(MonoBehaviour), true)]
    [CanEditMultipleObjects]
    public sealed class MonoBehaviourButtonEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, this.serializedObject, this);
            ButtonAttributeDrawer.AppendButtons(root, this.targets);
            return root;
        }
    }

    [CustomEditor(typeof(ScriptableObject), true)]
    [CanEditMultipleObjects]
    public sealed class ScriptableObjectButtonEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, this.serializedObject, this);
            ButtonAttributeDrawer.AppendButtons(root, this.targets);
            return root;
        }
    }
}
