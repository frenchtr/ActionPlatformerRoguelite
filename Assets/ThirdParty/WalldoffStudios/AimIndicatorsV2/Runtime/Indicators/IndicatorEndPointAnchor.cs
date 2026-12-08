using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// A live transform that follows an indicator's semantic end point. Children can
    /// therefore be attached to line hits, reflected path ends, spline ends, or a
    /// parabolic landing point without any glue code.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class IndicatorEndPointAnchor : MonoBehaviour
    {
        [SerializeField] private IndicatorBase source;
        [SerializeField] private bool alignWithEndDirection = true;

        public IndicatorBase Source => source;
        public bool AlignWithEndDirection => alignWithEndDirection;

        public void Configure(IndicatorBase indicator, bool alignDirection)
        {
            source = indicator != null
                ? indicator
                : throw new ArgumentNullException(nameof(indicator));
            alignWithEndDirection = alignDirection;
            RefreshNow();
        }

        public void RefreshNow()
        {
            Vector3 targetPosition;
            Quaternion targetRotation;
            if (source is IIndicatorEndPointProvider provider)
            {
                targetPosition = provider.EndPointWorld;
                targetRotation = alignWithEndDirection
                    ? provider.EndPointRotationWorld
                    : source.transform.rotation;
            }
            else
            {
                targetPosition = source.transform.position;
                targetRotation = source.transform.rotation;
            }

            // Avoid continuously dirtying edit-mode scenes when the endpoint did not
            // move. ExecuteAlways is still needed for truly live authoring updates.
            if ((transform.position - targetPosition).sqrMagnitude > 0.00000001f)
                transform.position = targetPosition;
            if (Quaternion.Angle(transform.rotation, targetRotation) > 0.001f)
                transform.rotation = targetRotation;
        }

        private void LateUpdate()
        {
            RefreshNow();
        }
    }

}
