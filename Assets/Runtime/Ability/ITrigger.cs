using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Input-agnostic activation policy. Caster only calls <see cref="Pull"/> / <see cref="Release"/>.
    /// </summary>
    public interface ITrigger
    {
        event Action Triggered;

        /// <summary>Raised when a hold/channel ends. Press triggers never raise this.</summary>
        event Action Stopped;

        void Pull();

        void Release();
    }
}
