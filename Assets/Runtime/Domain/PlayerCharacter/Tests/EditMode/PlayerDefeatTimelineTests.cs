using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class PlayerDefeatTimelineTests
    {
        private const string TimelinePath = "Assets/Runtime/Content/PlayerCharacter/Timeline/PlayerDefeat.playable";
        private const string PlayerPrefabPath = "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab";

        [Test]
        public void DefeatTimeline_SinksShakesFadesAndEndsOnASignal()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
            Assert.That(timeline, Is.Not.Null, "Run Tools/Player/Build Defeat Timeline to author the playable.");
            Assert.That(timeline.duration, Is.EqualTo(2.4d).Within(0.05d));

            var tracks = timeline.GetOutputTracks().ToList();
            var motionClips = tracks
                .Where(track => track.GetType().Name == "TransformTweenTrack")
                .SelectMany(track => track.GetClips())
                .ToList();
            Assert.That(motionClips.Any(Sink), Is.True, "The body should sink.");
            Assert.That(motionClips.Any(Additive), Is.True, "The body should shake on top of the sink.");

            var colorTrack = tracks.First(track => track.GetType().Name == "RendererColorTweenTrack");
            var fade = colorTrack.GetClips().OrderBy(clip => clip.end).Last();
            var fadeColor = new SerializedObject(fade.asset).FindProperty("to").colorValue;
            Assert.That(fadeColor.a, Is.EqualTo(0f).Within(0.001f));

            var markers = tracks
                .OfType<SignalTrack>()
                .SelectMany(track => track.GetMarkers().OfType<SignalEmitter>())
                .ToList();
            Assert.That(markers.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(markers.Any(marker => marker.time >= timeline.duration - 0.25d), Is.True);
        }

        [Test]
        public void PlayerPrefab_PlaysTheDefeatTimeline()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var director = prefab.GetComponent<PlayableDirector>();
            Assert.That(director, Is.Not.Null);
            Assert.That(director.playOnAwake, Is.False);
            Assert.That(AssetDatabase.GetAssetPath(director.playableAsset), Is.EqualTo(TimelinePath));

            var sequence = prefab.GetComponent<PlayerDefeatSequence>();
            Assert.That(sequence, Is.Not.Null);
            var sequenceObject = new SerializedObject(sequence);
            Assert.That(sequenceObject.FindProperty("deathFadeMaterial").objectReferenceValue, Is.Not.Null);
            Assert.That(sequenceObject.FindProperty("bodyRenderer").objectReferenceValue, Is.Not.Null);
            Assert.That(sequenceObject.FindProperty("gfxRoot").objectReferenceValue, Is.Not.Null);
            Assert.That(sequenceObject.FindProperty("motor").objectReferenceValue, Is.Not.Null);
            var impulse = sequenceObject.FindProperty("defeatImpulseVelocity").vector3Value;
            Assert.That(impulse.magnitude, Is.GreaterThan(0.9f));
            var receiver = prefab.GetComponent<SignalReceiver>();
            Assert.That(receiver, Is.Not.Null);
            var signalTrack = ((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<SignalTrack>().Single();
            Assert.That(director.GetGenericBinding(signalTrack), Is.EqualTo(receiver));
            Assert.That(prefab.transform.Find("DeathShot"), Is.Null);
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
