using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class GraphicColorProperty : IAnimatedProperty<Color>
    {
        private readonly Graphic graphic;

        public GraphicColorProperty(Graphic graphic)
        {
            this.graphic = graphic;
        }

        public Color Read()
        {
            return this.graphic.color;
        }

        public void Write(Color value)
        {
            this.graphic.color = value;
        }
    }
}
