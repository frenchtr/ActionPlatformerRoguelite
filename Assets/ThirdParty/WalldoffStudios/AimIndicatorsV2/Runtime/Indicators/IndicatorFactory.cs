using System;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Programmer-friendly static entry point for creating indicators. Assign
    /// <see cref="Current"/> to replace creation with a pool or DI-backed factory.
    /// </summary>
    public static class IndicatorFactory
    {
        private sealed class FactoryState
        {
            public IIndicatorFactory Current = new DefaultIndicatorFactory();
        }

        private static readonly FactoryState State = new FactoryState();

        /// <summary>
        /// The active creation policy. This ref-returning getter keeps assignment syntax
        /// source-compatible while allowing Unity's subsystem reset to own all mutable
        /// static state. Prefer <see cref="SetCurrent"/> for null validation.
        /// </summary>
        public static ref IIndicatorFactory Current
        {
            get
            {
                EnsureCurrentFactory();
                return ref State.Current;
            }
        }

        /// <summary>Replaces the active creation policy.</summary>
        public static void SetCurrent(IIndicatorFactory factory)
        {
            State.Current = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        /// <summary>Restores the package's default creation policy.</summary>
        public static void ResetCurrent()
        {
            State.Current = new DefaultIndicatorFactory();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            ResetCurrent();
        }

        private static void EnsureCurrentFactory()
        {
            if (State.Current == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(IndicatorFactory)}.{nameof(Current)} was assigned null. " +
                    $"Use {nameof(SetCurrent)} to inject a factory or " +
                    $"{nameof(ResetCurrent)} to restore the default.");
            }
        }

        public static IIndicator CreateIndicator(
            Transform parent,
            IndicatorType type,
            IndicatorOptions options = default)
        {
            return Current.CreateIndicator(parent, type, options);
        }

        public static IIndicator CreateIndicator(
            IndicatorType type,
            Transform parent,
            IndicatorOptions options = default)
        {
            return Current.CreateIndicator(parent, type, options);
        }

        public static TIndicator CreateIndicator<TIndicator>(
            Transform parent,
            IndicatorOptions options = default)
            where TIndicator : IndicatorBase
        {
            return Current.CreateIndicator<TIndicator>(parent, options);
        }

        public static ConeIndicator CreateCone(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<ConeIndicator>(parent, options);
        }

        public static LineIndicator CreateLine(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<LineIndicator>(parent, options);
        }

        public static LineBounceIndicator CreateLineBounce(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<LineBounceIndicator>(parent, options);
        }

        public static ParabolicIndicator CreateParabolic(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<ParabolicIndicator>(parent, options);
        }

        public static TargetIndicator CreateTarget(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<TargetIndicator>(parent, options);
        }

        public static CurvedIndicator CreateCurved(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<CurvedIndicator>(parent, options);
        }

        /// <summary>Creates an AnimationCurve-driven cubic spline indicator.</summary>
        public static CustomIndicator CreateCustom(
            Transform parent,
            IndicatorOptions options = default)
        {
            return CreateIndicator<CustomIndicator>(parent, options);
        }

        /// <summary>Creates every indicator in a reusable combination config.</summary>
        public static IndicatorCombinationInstance CreateCombination(
            Transform parent,
            IndicatorCombinationConfig configuration,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, configuration, resolver);
        }

        /// <summary>Creates a drag-and-drop combination asset.</summary>
        public static IndicatorCombinationInstance CreateCombination(
            Transform parent,
            IndicatorCombinationAsset asset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, asset, resolver);
        }

        /// <summary>Creates a combination exported as a JSON/TXT TextAsset.</summary>
        public static IndicatorCombinationInstance CreateCombination(
            Transform parent,
            TextAsset jsonAsset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, jsonAsset, resolver);
        }

        public static IndicatorCombinationInstance CreateCombinationFromJson(
            Transform parent,
            string json,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.CreateFromJson(parent, json, resolver);
        }
    }

    /// <summary>Convenience syntax for creating an indicator directly from its parent.</summary>
    public static class IndicatorFactoryExtensions
    {
        public static IIndicator CreateIndicator(
            this Transform parent,
            IndicatorType type,
            IndicatorOptions options = default)
        {
            return IndicatorFactory.CreateIndicator(parent, type, options);
        }

        public static TIndicator CreateIndicator<TIndicator>(
            this Transform parent,
            IndicatorOptions options = default)
            where TIndicator : IndicatorBase
        {
            return IndicatorFactory.CreateIndicator<TIndicator>(parent, options);
        }

        public static IIndicator CreateIndicator(
            this GameObject parent,
            IndicatorType type,
            IndicatorOptions options = default)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            return IndicatorFactory.CreateIndicator(parent.transform, type, options);
        }

        public static TIndicator CreateIndicator<TIndicator>(
            this GameObject parent,
            IndicatorOptions options = default)
            where TIndicator : IndicatorBase
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            return IndicatorFactory.CreateIndicator<TIndicator>(parent.transform, options);
        }
    }
}
