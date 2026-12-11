namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// A choice that can name the prerequisites it checks before it is offered.
    /// </summary>
    public interface IOfferingPrerequisites
    {
        OfferingPrerequisite[] Prerequisites { get; }
    }
}
