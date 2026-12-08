using System.Collections.Generic;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Common runtime contract implemented by every indicator supplied by this package.
    /// Consumers can depend on this interface instead of a concrete MonoBehaviour.
    /// </summary>
    public interface IIndicator
    {
        IndicatorType IndicatorType { get; }
        GameObject GameObject { get; }
        Transform Transform { get; }
        IndicatorSettings Settings { get; }
        bool Is2D { get; set; }
        bool IsInitialized { get; }
        bool IsVisible { get; }

        void Initialize();
        void ToggleAim(bool toggle);
        void ApplyOptions(IndicatorOptions options);
    }

    /// <summary>An indicator whose aim can be driven with a two-dimensional input value.</summary>
    public interface IAimDirectionIndicator
    {
        void UpdateAim(Vector2 aimDirection);
    }

    /// <summary>An indicator that exposes the package fill animation.</summary>
    public interface IFillableIndicator
    {
        void AnimateFillAmount();
        void SetFillAmount(float fillAmount);
    }

    /// <summary>An indicator with a runtime-adjustable field of view.</summary>
    public interface IFieldOfViewIndicator
    {
        float FieldOfView { get; }
        void SetFOV(float fieldOfView);
    }

    /// <summary>
    /// Provides the live semantic end of an indicator path. Combination attachments
    /// use this capability so children follow collisions, bounces, curves, and moving
    /// parabolic landing points automatically.
    /// </summary>
    public interface IIndicatorEndPointProvider
    {
        Vector3 EndPointWorld { get; }
        Quaternion EndPointRotationWorld { get; }
    }

    /// <summary>
    /// Injectable creation contract. Call <see cref="IndicatorFactory.SetCurrent"/>
    /// when a project needs its own spawning, pooling, or dependency-injection policy.
    /// </summary>
    public interface IIndicatorFactory
    {
        IIndicator CreateIndicator(Transform parent, IndicatorType type, IndicatorOptions options);

        TIndicator CreateIndicator<TIndicator>(Transform parent, IndicatorOptions options)
            where TIndicator : IndicatorBase;
    }

    /// <summary>Resolves the shared mesh material used when no override is supplied.</summary>
    public interface IIndicatorMaterialProvider
    {
        Material GetMaterial(IndicatorType type);
    }

    /// <summary>
    /// Optional extension for material providers that support URP projector decals.
    /// Existing custom mesh-only providers remain source compatible.
    /// </summary>
    public interface IIndicatorDecalMaterialProvider
    {
        Material GetDecalMaterial(IndicatorType type);
    }

    /// <summary>
    /// Optional grouping contract. Indicators do not need a collection/controller in
    /// order to exist; this is only for callers that want batch operations.
    /// </summary>
    public interface IIndicatorCollection
    {
        IEnumerable<IIndicator> Indicators { get; }
        bool RegisterIndicator(IIndicator indicator);
        bool UnregisterIndicator(IIndicator indicator);
    }
}
