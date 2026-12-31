using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class ImageFillAmountProperty : IAnimatedProperty<float>
    {
        private readonly Image image;

        public ImageFillAmountProperty(Image image)
        {
            this.image = image;
        }

        public float Read()
        {
            return this.image.fillAmount;
        }

        public void Write(float value)
        {
            this.image.fillAmount = value;
        }
    }
}
