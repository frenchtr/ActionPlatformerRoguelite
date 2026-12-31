using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class Door : MonoBehaviour
    {
        [SerializeField]
        private OpenMechanism mechanismSource;

        [SerializeField]
        private OpenableBehaviour openableBehaviour;

        [SerializeField]
        private OpenOnTriggerBehaviour openOnTrigger;

        private void Awake()
        {
            if (this.mechanismSource is not IOpenMechanism mechanism)
            {
                throw new InvalidOperationException(
                    $"{nameof(Door)} requires a component implementing {nameof(IOpenMechanism)}.");
            }

            if (this.openableBehaviour == null)
            {
                this.openableBehaviour = this.GetComponent<OpenableBehaviour>();
            }

            if (this.openableBehaviour == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(Door)} requires an {nameof(OpenableBehaviour)}.");
            }

            if (this.openOnTrigger == null)
            {
                this.openOnTrigger = this.GetComponent<OpenOnTriggerBehaviour>();
            }

            if (this.openOnTrigger == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(Door)} requires an {nameof(OpenOnTriggerBehaviour)}.");
            }

            var openable = new Openable(mechanism);
            this.openableBehaviour.Initialize(openable);
            this.openOnTrigger.Initialize(openable);
        }

        private void OnDestroy()
        {
            this.openOnTrigger?.Dispose();
        }

        private void Reset()
        {
            this.openableBehaviour = this.GetComponent<OpenableBehaviour>();
            this.openOnTrigger = this.GetComponent<OpenOnTriggerBehaviour>();
            this.mechanismSource = this.GetComponent<OpenMechanism>();
        }
    }
}
