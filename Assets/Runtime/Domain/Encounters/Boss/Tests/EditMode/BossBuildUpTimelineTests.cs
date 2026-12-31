using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossBuildUpTimelineTests
    {
        private const string TimelinePath = "Assets/Runtime/Content/Encounters/Boss/Timeline/BossBuildUp.playable";
        private const string DeathTimelinePath = "Assets/Runtime/Content/Encounters/Boss/Timeline/BossDeath.playable";
        private const string BossPrefabPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";

        [Test]
        public void BuildUpTimeline_LoomsDarkensAndSignalsTheEnd()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
            Assert.That(timeline, Is.Not.Null, "Run Tools/Boss/Build Build-Up Timeline to author the playable.");
            Assert.That(timeline.duration, Is.EqualTo(6d).Within(0.05d));

            var tracks = timeline.GetOutputTracks().ToList();
            Assert.That(tracks.Any(track => track.GetType().Name == "CinemachineTrack"), Is.False);

            var motion = tracks
                .Where(track => track.GetType().Name == "TransformTweenTrack")
                .SelectMany(track => track.GetClips())
                .ToList();
            Assert.That(motion.Any(Loom), Is.True, "The body should rise about 0.35.");
            Assert.That(motion.Any(Settle), Is.True, "The body should settle back to rest.");

            var colorTrack = tracks.First(track => track.GetType().Name == "RendererColorTweenTrack");
            var returning = colorTrack.GetClips().OrderBy(clip => clip.end).Last();
            var returned = new SerializedObject(returning.asset).FindProperty("to").colorValue;
            Assert.That(returned.r, Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(returned.a, Is.EqualTo(1f).Within(0.001f));

            var markers = tracks
                .OfType<SignalTrack>()
                .SelectMany(track => track.GetMarkers().OfType<SignalEmitter>())
                .ToList();
            Assert.That(markers, Is.Not.Empty);
            Assert.That(markers.Any(marker => marker.time >= timeline.duration - 0.25d), Is.True);
        }

        [Test]
        public void BossPrefab_PlaysTheBuildUpFromASecondDirector()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var deathDirector = prefab.GetComponent<PlayableDirector>();
            Assert.That(deathDirector, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(deathDirector.playableAsset), Is.EqualTo(DeathTimelinePath));

            var buildUp = prefab.transform.Find("BossBuildUp");
            Assert.That(buildUp, Is.Not.Null);
            var director = buildUp.GetComponent<PlayableDirector>();
            Assert.That(director, Is.Not.Null);
            Assert.That(director.playOnAwake, Is.False);
            Assert.That(director.extrapolationMode, Is.EqualTo(DirectorWrapMode.None));
            Assert.That(AssetDatabase.GetAssetPath(director.playableAsset), Is.EqualTo(TimelinePath));
            var receiver = buildUp.GetComponent<SignalReceiver>();
            Assert.That(receiver, Is.Not.Null);
            Assert.That(receiver.Count(), Is.EqualTo(1));
            Assert.That(receiver.GetReactionAtIndex(0).GetPersistentMethodName(0), Is.EqualTo("CompleteBuildUp"));
            Assert.That(
                buildUp.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss.BossEncounterBuildUp>(),
                Is.Not.Null);

            var shot = buildUp.Find("BuildUpShot");
            Assert.That(shot, Is.Not.Null);
            Assert.That(shot.gameObject.activeSelf, Is.False, "The look camera stays off until the build-up plays.");
            var cameraType = System.Type.GetType("Unity.Cinemachine.CinemachineCamera, Unity.Cinemachine");
            Assert.That(cameraType, Is.Not.Null);
            var camera = shot.GetComponent(cameraType);
            Assert.That(camera, Is.Not.Null);
            var priority = new SerializedObject(camera).FindProperty("Priority.m_Value");
            Assert.That(priority, Is.Not.Null);
            Assert.That(priority.intValue, Is.GreaterThan(10));
            var gate = new SerializedObject(
                    buildUp.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss.BossEncounterBuildUp>())
                .FindProperty("inputGate");
            Assert.That(gate.objectReferenceValue, Is.Not.Null);
        }

        private static bool Loom(TimelineClip clip)
        {
            var serialized = new SerializedObject(clip.asset);
            return serialized.FindProperty("channel").enumValueIndex == 0
                && serialized.FindProperty("to").vector3Value.y > 0.3f;
        }

        private static bool Settle(TimelineClip clip)
        {
            var serialized = new SerializedObject(clip.asset);
            return serialized.FindProperty("channel").enumValueIndex == 0
                && serialized.FindProperty("from").vector3Value.y > 0.3f
                && serialized.FindProperty("to").vector3Value.y == 0f;
        }
    }
}
