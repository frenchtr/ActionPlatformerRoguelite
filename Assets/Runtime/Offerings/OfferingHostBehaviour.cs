using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public class OfferingHostBehaviour : MonoBehaviour, IOfferingHost
    {
        public bool TryGet<T>(out T capability) where T : class
        {
            capability = this.GetComponent<T>();
            return capability != null;
        }
    }
}
