using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Tracks;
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
        private const string SampleFolder = "Assets/Runtime/TimelineAnimation/Samples";
        private const string SampleAssetPath = SampleFolder + "/TransformTweenSample.playable";

        [MenuItem("Tools/Timeline Animation/Create Transform Tween Sample Timeline")]
        public static void CreateSampleTimeline()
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

            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(SampleAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(SampleAssetPath);
            }

            AssetDatabase.CreateAsset(timeline, SampleAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = timeline;
            EditorGUIUtility.PingObject(timeline);
            Debug.Log($"Created sample Timeline at {SampleAssetPath}. Bind each track to a Transform on a PlayableDirector.");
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
