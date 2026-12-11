using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IDraftSympathy
    {
        bool IsArmed { get; }

        IReadOnlyList<BuildTag> LeanToward { get; }

        IReadOnlyList<BuildTag> Drop { get; }

        void Arm(IReadOnlyList<BuildTag> leanToward, IReadOnlyList<BuildTag> drop);

        void Disarm();
    }
}
