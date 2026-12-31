using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossDeathTimelineTests
    {
        private const string TimelinePath = "Assets/Runtime/Content/Encounters/Boss/Timeline/BossDeath.playable";
        private const string BossPrefabPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";

        [Test]
        public void DeathTimeline_ContainsShotBodyAudioAndCompletionSignals()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
            Assert.That(timeline, Is.Not.Null, "Run Tools/Boss/Build Death Timeline to author the playable.");
            Assert.That(timeline.duration, Is.EqualTo(2.6d).Within(0.05d));

            var tracks = timeline.GetOutputTracks().ToList();
            Assert.That(tracks.Any(track => track.GetType().Name == "CinemachineTrack"), Is.True);
            var motionClips = tracks
                .Where(track => track.GetType().Name == "TransformTweenTrack")
                .SelectMany(track => track.GetClips())
                .ToList();
            Assert.That(motionClips.Any(clip => Sink(clip)), Is.True, "The body should slide down through the floor.");
            Assert.That(motionClips.Any(clip => Additive(clip)), Is.True, "The body should shake on top of the slide.");
            var colorTrack = tracks.First(track => track.GetType().Name == "RendererColorTweenTrack");
            var fade = colorTrack.GetClips().OrderBy(clip => clip.end).Last();
            var fadeColor = new SerializedObject(fade.asset).FindProperty("to").colorValue;
            Assert.That(fadeColor.a, Is.EqualTo(0f).Within(0.001f));
            Assert.That(tracks.Any(track => track is ActivationTrack), Is.True);

            var signals = tracks.OfType<SignalTrack>().ToList();
            Assert.That(signals, Is.Not.Empty);
            var markers = signals.SelectMany(track => track.GetMarkers().OfType<SignalEmitter>()).ToList();
            Assert.That(markers.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(markers.Any(marker => marker.time >= timeline.duration - 0.25d), Is.True);
        }

        [Test]
        public void BossPrefab_PlaysTheDeathTimelineFromACloseShot()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var director = prefab.GetComponent<PlayableDirector>();
            Assert.That(director, Is.Not.Null);
            Assert.That(director.playOnAwake, Is.False);
            Assert.That(AssetDatabase.GetAssetPath(director.playableAsset), Is.EqualTo(TimelinePath));
            var celebration = prefab.GetComponent<BossDeathCelebration>();
            Assert.That(celebration, Is.Not.Null);
            var celebrationObject = new SerializedObject(celebration);
            Assert.That(celebrationObject.FindProperty("deathFadeMaterial").objectReferenceValue, Is.Not.Null);
            Assert.That(celebrationObject.FindProperty("bodyRenderer").objectReferenceValue, Is.Not.Null);
            Assert.That(prefab.GetComponent<SignalReceiver>(), Is.Not.Null);

            var shot = prefab.transform.Find("DeathShot");
            Assert.That(shot, Is.Not.Null);
            var cameraType = System.Type.GetType("Unity.Cinemachine.CinemachineCamera, Unity.Cinemachine");
            Assert.That(cameraType, Is.Not.Null);
            Assert.That(shot.GetComponent(cameraType), Is.Not.Null);
        }

        private static bool Sink(TimelineClip clip)
        {
            var serialized = new SerializedObject(clip.asset);
            return serialized.FindProperty("channel").enumValueIndex == 0
                && serialized.FindProperty("to").vector3Value.y < -1f;
        }

        private static bool Additive(TimelineClip clip)
        {
            return new SerializedObject(clip.asset).FindProperty("blendMode").enumValueIndex == 1;
        }
    }
}
