using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Identity component for a GameObject that needs to be an effect source.
    /// </summary>
    public sealed class EffectSourceIdentity : MonoBehaviour, IGameObjectEffectSource
    {
        public GameObject GameObject => this.gameObject;

        public static EffectSourceIdentity Of(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return null;
            }

            var identity = gameObject.GetComponent<EffectSourceIdentity>();
            if (identity == null)
            {
                identity = gameObject.AddComponent<EffectSourceIdentity>();
            }

            return identity;
        }
    }
}
