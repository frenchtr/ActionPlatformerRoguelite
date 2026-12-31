using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Animates a mesh/renderer color through a MaterialPropertyBlock (URP <c>_BaseColor</c> by default).
    /// Suitable for telegraph meshes without mutating shared materials.
    /// </summary>
    [TrackColor(1f, 0.45f, 0.2f)]
    [TrackBindingType(typeof(Renderer))]
    [TrackClipType(typeof(RendererColorTweenClip))]
    public class RendererColorTweenTrack : TrackAsset
    {
        [SerializeField]
        [Tooltip("Material slot on the bound Renderer.")]
        private int materialIndex;

        [SerializeField]
        [Tooltip("Shader color property. Telegraph / URP Lit use _BaseColor.")]
        private string colorPropertyName = RendererColorProperty.DefaultColorPropertyName;

        [SerializeField]
        [Tooltip("Also write _Color when the material exposes it (built-in / some Unlit shaders).")]
        private bool alsoSetLegacyColor = true;

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<RendererColorTweenMixerBehaviour>.Create(graph, inputCount);
            var mixer = playable.GetBehaviour();
            mixer.Session = TimelineAnimationSession.GetOrCreate(go);
            mixer.Director = go != null ? go.GetComponent<PlayableDirector>() : null;
            TweenMixerUtility.CaptureClipWindows(this, inputCount, out var starts, out var ends);
            mixer.ClipStarts = starts;
            mixer.ClipEnds = ends;
            mixer.MaterialIndex = this.materialIndex;
            mixer.ColorPropertyName = this.colorPropertyName;
            mixer.AlsoSetLegacyColor = this.alsoSetLegacyColor;
            return playable;
        }

        public void ConfigureForTests(
            int materialIndexValue = 0,
            string colorPropertyNameValue = RendererColorProperty.DefaultColorPropertyName,
            bool alsoSetLegacyColorValue = true)
        {
            this.materialIndex = materialIndexValue;
            this.colorPropertyName = colorPropertyNameValue;
            this.alsoSetLegacyColor = alsoSetLegacyColorValue;
        }
    }
}
