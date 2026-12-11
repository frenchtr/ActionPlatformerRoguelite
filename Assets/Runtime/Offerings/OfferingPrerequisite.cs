using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// One condition a choice must meet before it can be presented or granted.
    /// New kinds are new subclasses. A list of these is all-of.
    /// </summary>
    public abstract class OfferingPrerequisite : ScriptableObject
    {
        public abstract bool IsMet(IRunHost host);
    }
}
