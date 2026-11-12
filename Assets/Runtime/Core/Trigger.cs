using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core
{
    public class Trigger : MonoBehaviour
    {
        public event Action<Collider> Entered;
        public event Action<Collider> Stayed;
        public event Action<Collider> Exited;

        private void Reset()
        {
            if (!this.TryGetComponent(out Collider triggerCollider))
            {
                triggerCollider = this.gameObject.AddComponent<BoxCollider>();
            }
            
            triggerCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            this.Entered?.Invoke(other);
        }
        
        private void OnTriggerStay(Collider other)
        {
            this.Stayed?.Invoke(other);
        }
        
        private void OnTriggerExit(Collider other)
        {
            this.Exited?.Invoke(other);
        }
    }
}
