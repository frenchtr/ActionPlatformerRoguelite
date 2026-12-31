using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.TimelineAnimation
{
    /// <summary>
    /// Creates a sample Timeline demonstrating sequential, overlapping, and cross-track blending.
    /// </summary>
    public static class TimelineAnimationSampleMenu
    {
        private const string SampleFolder = "Assets/Runtime/Content/TimelineAnimation/Samples";
        private const string TransformSamplePath = SampleFolder + "/TransformTweenSample.playable";
        private const string UiSamplePath = SampleFolder + "/UiTweenSample.playable";

        [MenuItem("Tools/Timeline Animation/Create Transform Tween Sample Timeline")]
        public static void CreateTransformSampleTimeline()
        {
            EnsureFolder(SampleFolder);

            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            var positionTrack = timeline.CreateTrack<TransformTweenTrack>(null, "Position Override");
            var positionClip = positionTrack.CreateDefaultClip();
            positionClip.start = 0.0;
            positionClip.duration = 2.0;
            positionClip.displayName = "Move X 0→10";
            ((TransformTweenClip)positionClip.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                Ease.InOutQuad);

            var overlapTrack = timeline.CreateTrack<TransformTweenTrack>(null, "Position Additive");
            var additiveClip = overlapTrack.CreateDefaultClip();
            additiveClip.start = 1.0;
            additiveClip.duration = 2.0;
            additiveClip.displayName = "Additive Y pulse";
            ((TransformTweenClip)additiveClip.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(0f, 2f, 0f),
                Ease.OutSine,
                ValueMode.Relative,
                BlendMode.Additive);

            var scaleTrack = timeline.CreateTrack<TransformTweenTrack>(null, "Scale");
            var scaleClip = scaleTrack.CreateDefaultClip();
            scaleClip.start = 0.5;
            scaleClip.duration = 1.5;
            scaleClip.displayName = "Scale 1→1.5";
            ((TransformTweenClip)scaleClip.asset).ConfigureForTests(
                TransformChannel.Scale,
                Vector3.one,
                new Vector3(1.5f, 1.5f, 1.5f),
                Ease.OutQuad);

            var rotationTrack = timeline.CreateTrack<TransformTweenTrack>(null, "Rotation");
            var rotationClip = rotationTrack.CreateDefaultClip();
            rotationClip.start = 2.0;
            rotationClip.duration = 1.0;
            rotationClip.displayName = "Yaw 0→90";
            ((TransformTweenClip)rotationClip.asset).ConfigureForTests(
                TransformChannel.Rotation,
                Vector3.zero,
                new Vector3(0f, 90f, 0f),
                Ease.InOutCubic);

            SaveTimeline(timeline, TransformSamplePath);
            Debug.Log($"Created sample Timeline at {TransformSamplePath}. Bind each track to a Transform on a PlayableDirector.");
        }

        [MenuItem("Tools/Timeline Animation/Create UI Tween Sample Timeline")]
        public static void CreateUiSampleTimeline()
        {
            EnsureFolder(SampleFolder);

            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            var alphaTrack = timeline.CreateTrack<CanvasGroupTweenTrack>(null, "CanvasGroup Alpha");
            var alphaClip = alphaTrack.CreateDefaultClip();
            alphaClip.start = 0.0;
            alphaClip.duration = 1.0;
            alphaClip.displayName = "Fade in 0→1";
            ((CanvasGroupTweenClip)alphaClip.asset).ConfigureForTests(0f, 1f, Ease.OutQuad);

            var rectTrack = timeline.CreateTrack<RectTransformTweenTrack>(null, "Anchored Position");
            var rectClip = rectTrack.CreateDefaultClip();
            rectClip.start = 0.0;
            rectClip.duration = 1.0;
            rectClip.displayName = "Slide in";
            ((RectTransformTweenClip)rectClip.asset).ConfigureForTests(
                RectTransformChannel.AnchoredPosition,
                new Vector2(0f, -40f),
                Vector2.zero,
                Ease.OutCubic);

            var colorTrack = timeline.CreateTrack<GraphicColorTweenTrack>(null, "Graphic Color");
            var colorClip = colorTrack.CreateDefaultClip();
            colorClip.start = 0.5;
            colorClip.duration = 1.0;
            colorClip.displayName = "Flash color";
            ((GraphicColorTweenClip)colorClip.asset).ConfigureForTests(
                Color.white,
                new Color(1f, 0.85f, 0.4f, 1f),
                Ease.InOutSine);

            var fillTrack = timeline.CreateTrack<ImageFillTweenTrack>(null, "Image Fill");
            var fillClip = fillTrack.CreateDefaultClip();
            fillClip.start = 0.0;
            fillClip.duration = 1.5;
            fillClip.displayName = "Fill 0→1";
            ((ImageFillTweenClip)fillClip.asset).ConfigureForTests(0f, 1f, Ease.Linear);

            SaveTimeline(timeline, UiSamplePath);
            Debug.Log(
                $"Created sample Timeline at {UiSamplePath}. Bind CanvasGroup, RectTransform, Graphic, and Image tracks on a PlayableDirector.");
        }

        [MenuItem("Tools/Timeline Animation/Create Renderer Color Sample Timeline")]
        public static void CreateRendererColorSampleTimeline()
        {
            EnsureFolder(SampleFolder);

            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var track = timeline.CreateTrack<RendererColorTweenTrack>(null, "Renderer Color");
            track.ConfigureForTests();

            var clip = track.CreateDefaultClip();
            clip.start = 0.0;
            clip.duration = 1.0;
            clip.displayName = "Telegraph pulse";
            ((RendererColorTweenClip)clip.asset).ConfigureForTests(
                new Color(1f, 0.72f, 0.12f, 0.2f),
                new Color(1f, 0.72f, 0.12f, 0.7f),
                Ease.InOutSine);

            var path = SampleFolder + "/RendererColorTweenSample.playable";
            SaveTimeline(timeline, path);
            Debug.Log($"Created sample Timeline at {path}. Bind the track to a MeshRenderer (e.g. telegraph mesh).");
        }

        private static void SaveTimeline(TimelineAsset timeline, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AssetDatabase.CreateAsset(timeline, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = timeline;
            EditorGUIUtility.PingObject(timeline);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parts = folder.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
