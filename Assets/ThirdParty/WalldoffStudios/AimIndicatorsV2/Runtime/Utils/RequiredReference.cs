using System;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Central fail-fast checks for references that setup promises to provide.
    /// Optional state should not use this helper.
    /// </summary>
    internal static class RequiredReference
    {
        public static T Component<T>(UnityEngine.Component owner)
            where T : UnityEngine.Component
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));

            T component = owner.GetComponent<T>();
            if (component != null) return component;

            throw new MissingComponentException(
                $"{owner.GetType().Name} '{owner.name}' requires a " +
                $"{typeof(T).Name} on the same GameObject. Do not remove required " +
                "indicator components independently; remove the complete indicator instead.");
        }

        public static T Alive<T>(
            T value,
            UnityEngine.Object owner,
            string referenceName)
            where T : UnityEngine.Object
        {
            if (value != null) return value;

            string ownerDescription = owner != null
                ? $"{owner.GetType().Name} '{owner.name}'"
                : "The owning object";
            throw new MissingReferenceException(
                $"{ownerDescription} requires '{referenceName}', but it is unassigned " +
                "or has been destroyed. Assign it during setup and do not destroy " +
                "owned objects independently.");
        }

    }
}
