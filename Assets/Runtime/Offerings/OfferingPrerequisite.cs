using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// One condition an offering must meet before it can be presented.
    /// New kinds are new subclasses. A list of these is all-of.
    /// </summary>
    public abstract class OfferingPrerequisite : ScriptableObject
    {
        public abstract bool IsMet(IOfferingHost host);
    }
}
