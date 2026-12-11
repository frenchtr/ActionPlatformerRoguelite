using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public sealed class DraftSympathyBehaviour : MonoBehaviour, IDraftSympathy
    {
        private BuildTag[] leanToward = System.Array.Empty<BuildTag>();
        private BuildTag[] drop = System.Array.Empty<BuildTag>();

        public bool IsArmed => this.leanToward.Length > 0;

        public IReadOnlyList<BuildTag> LeanToward => this.leanToward;

        public IReadOnlyList<BuildTag> Drop => this.drop;

        public void Arm(IReadOnlyList<BuildTag> leanToward, IReadOnlyList<BuildTag> drop)
        {
            this.leanToward = Copy(leanToward);
            this.drop = Copy(drop);
        }

        public void Disarm()
        {
            this.leanToward = System.Array.Empty<BuildTag>();
            this.drop = System.Array.Empty<BuildTag>();
        }

        private static BuildTag[] Copy(IReadOnlyList<BuildTag> source)
        {
            if (source == null || source.Count == 0)
            {
                return System.Array.Empty<BuildTag>();
            }

            var copy = new BuildTag[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
