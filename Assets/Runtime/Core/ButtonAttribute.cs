using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class ButtonAttribute : Attribute
    {
        public string Label { get; }

        public ButtonAttribute(string label = null)
        {
            this.Label = label;
        }
    }
}
