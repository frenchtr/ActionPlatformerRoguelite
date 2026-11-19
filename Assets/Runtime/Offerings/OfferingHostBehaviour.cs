using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// Explicit player capability façade for offerings. Capabilities are registered in Awake
    /// from colocated components instead of ad-hoc GetComponent scans at apply time.
    /// </summary>
    public class OfferingHostBehaviour : MonoBehaviour, IOfferingHost
    {
        private readonly Dictionary<Type, object> capabilities = new();

        private void Awake()
        {
            this.RegisterPresentCapabilities();
        }

        public void Register<T>(T capability) where T : class
        {
            if (capability == null)
            {
                return;
            }

            this.capabilities[typeof(T)] = capability;
        }

        public bool TryGet<T>(out T capability) where T : class
        {
            if (this.capabilities.TryGetValue(typeof(T), out var boxed) && boxed is T typed)
            {
                capability = typed;
                return true;
            }

            // Fallback for components that wake after this host (edit-mode / late add).
            capability = this.GetComponent<T>();
            if (capability != null)
            {
                this.capabilities[typeof(T)] = capability;
                return true;
            }

            capability = null;
            return false;
        }

        private void RegisterPresentCapabilities()
        {
            var behaviours = this.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour == null || ReferenceEquals(behaviour, this))
                {
                    continue;
                }

                var interfaces = behaviour.GetType().GetInterfaces();
                for (var j = 0; j < interfaces.Length; j++)
                {
                    var contract = interfaces[j];
                    if (!contract.IsInterface || contract == typeof(IOfferingHost))
                    {
                        continue;
                    }

                    // Only register gameplay capability ports (loadouts / inventories), not Unity interfaces.
                    if (contract.Namespace == null
                        || !contract.Namespace.StartsWith(
                            "TravisRFrench.ActionPlatformerRoguelite",
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    this.capabilities[contract] = behaviour;
                }
            }
        }
    }
}
