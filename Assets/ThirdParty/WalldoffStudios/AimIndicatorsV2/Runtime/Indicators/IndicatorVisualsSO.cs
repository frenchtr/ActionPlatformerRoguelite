using System;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    [CreateAssetMenu(fileName = "Indicator Visuals", menuName = "WalldoffStudios/AimIndicatorsV2/Indicator Visuals")]
    public class IndicatorVisualsSO : ScriptableObject
    {
        [SerializeField] private Texture2D[] coneTextures = null;
        [SerializeField] private Texture2D[] lineTextures = null;
        [SerializeField] private Texture2D[] parabolicTextures = null;
        [SerializeField] private Texture2D[] targetTextures = null;
        [SerializeField] private Texture2D[] curvedTextures = null;

        public Tuple<Texture2D, int> GetTextureAndIndex(IndicatorType type, int index, bool next)
        {
            Texture2D tex;
            int texIndex;

            switch (type)
            {
                case IndicatorType.CONE:
                    if (coneTextures == null || coneTextures.Length == 0) return null;

                    texIndex = next ? index % coneTextures.Length : (index + coneTextures.Length) % coneTextures.Length;
                    tex = coneTextures[texIndex];
                    break;

                case IndicatorType.LINE:
                case IndicatorType.LINE_BOUNCE:
                    if (lineTextures == null || lineTextures.Length == 0) return null;

                    texIndex = next ? index % lineTextures.Length : (index + lineTextures.Length) % lineTextures.Length;
                    tex = lineTextures[texIndex];
                    break;

                case IndicatorType.PARABOLIC:
                    if (parabolicTextures == null || parabolicTextures.Length == 0) return null;

                    texIndex = next ? index % parabolicTextures.Length : (index + parabolicTextures.Length) % parabolicTextures.Length;
                    tex = parabolicTextures[texIndex];
                    break;

                case IndicatorType.TARGET:
                    if (targetTextures == null || targetTextures.Length == 0) return null;

                    texIndex = next ? index % targetTextures.Length : (index + targetTextures.Length) % targetTextures.Length;
                    tex = targetTextures[texIndex];
                    break;

                case IndicatorType.CURVED:
                    if (curvedTextures == null || curvedTextures.Length == 0) return null;

                    texIndex = next ? index % curvedTextures.Length : (index + curvedTextures.Length) % curvedTextures.Length;
                    tex = curvedTextures[texIndex];
                    break;

                case IndicatorType.CUSTOM:
                    return null;

                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }

            return new Tuple<Texture2D, int>(tex, texIndex);
        }
    }
}
