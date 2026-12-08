using System;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Drag-and-drop asset form of an indicator combination. Create one from the
    /// Create menu and edit its serialized configuration in the Inspector, or fill
    /// it from code with <see cref="SetConfiguration"/>, then assign it to an
    /// <see cref="IndicatorCombinationSpawner"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Indicator Combination",
        menuName = "WalldoffStudios/AimIndicatorsV2/Indicator Combination")]
    public sealed class IndicatorCombinationAsset : ScriptableObject
    {
        [SerializeField] private IndicatorCombinationConfig configuration =
            new IndicatorCombinationConfig();

        public IndicatorCombinationConfig Configuration
        {
            get
            {
                if (configuration == null)
                    configuration = new IndicatorCombinationConfig();
                configuration.Normalize();
                return configuration;
            }
        }

        public void SetConfiguration(IndicatorCombinationConfig value)
        {
            configuration = value != null
                ? value.Clone()
                : throw new ArgumentNullException(nameof(value));
        }

        public string ToJson(bool prettyPrint = true) =>
            Configuration.ToJson(prettyPrint);

        public IndicatorCombinationInstance Spawn(
            Transform parent,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, Configuration, resolver);
        }
    }
}
