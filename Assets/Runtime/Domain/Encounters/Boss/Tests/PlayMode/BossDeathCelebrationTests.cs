using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class BossDeathCelebrationTests
    {
        [UnityTest]
        public IEnumerator DeathTimeline_HoldsTheBodyUntilTheCompletionSignal()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var root = new GameObject("BossDeathTest");
            root.SetActive(false);
            root.AddComponent<AudioListener>();
            var gfx = new GameObject("GFX").transform;
            gfx.SetParent(root.transform, false);
            gfx.localScale = Vector3.one;

            var health = root.AddComponent<HealthBehaviour>();
            var death = root.AddComponent<EnemyDeath>();
            SetObject(death, "healthBehaviour", health);
            SetObject(death, "signalBus", bus);

            var director = root.AddComponent<PlayableDirector>();
            var timeline = BuildTimeline(out var complete);
            director.playableAsset = timeline;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            director.extrapolationMode = DirectorWrapMode.None;

            var scaleTrack = FindTrack<TransformTweenTrack>(timeline);
            director.SetGenericBinding(scaleTrack, gfx);

            var celebration = root.AddComponent<BossDeathCelebration>();
            var receiver = root.AddComponent<SignalReceiver>();
            var reaction = new UnityEvent();
            reaction.AddListener(celebration.CompleteCelebration);
            receiver.AddReaction(complete, reaction);
            BindSignalTracks(director, timeline, receiver);

            SetObject(celebration, "signalBus", bus);
            root.SetActive(true);

            var celebrated = new List<BossDeathCelebratedSignal>();
            ((TravisRFrench.Signals.ISignalBus)bus).Subscribe<BossDeathCelebratedSignal>(celebrated.Add);

            ((TravisRFrench.Signals.ISignalBus)bus).Publish(new DiedSignal { Target = health });

            yield return new WaitForSeconds(0.08f);

            Assert.That(celebrated, Is.Empty);
            Assert.That(root != null, Is.True);
            Assert.That(gfx.localScale.y, Is.GreaterThan(1.05f));

            yield return new WaitForSeconds(0.45f);
            yield return new WaitForFixedUpdate();

            Assert.That(celebrated.Count, Is.EqualTo(1));
            yield return null;
            Assert.That(root == null, Is.True);

            Object.DestroyImmediate(timeline);
            Object.DestroyImmediate(complete);
            Object.DestroyImmediate(bus);
        }

        [UnityTest]
        public IEnumerator RunEndDuringTheTimeline_DoesNotPublishCelebration()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var root = new GameObject("BossDeathCancelTest");
            root.SetActive(false);
            root.AddComponent<AudioListener>();
            var health = root.AddComponent<HealthBehaviour>();
            var death = root.AddComponent<EnemyDeath>();
            SetObject(death, "healthBehaviour", health);
            SetObject(death, "signalBus", bus);

            var director = root.AddComponent<PlayableDirector>();
            var timeline = BuildTimeline(out var complete);
            director.playableAsset = timeline;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;

            var celebration = root.AddComponent<BossDeathCelebration>();
            var receiver = root.AddComponent<SignalReceiver>();
            var reaction = new UnityEvent();
            reaction.AddListener(celebration.CompleteCelebration);
            receiver.AddReaction(complete, reaction);
            BindSignalTracks(director, timeline, receiver);

            SetObject(celebration, "signalBus", bus);
            root.SetActive(true);

            var celebrated = new List<BossDeathCelebratedSignal>();
            ((TravisRFrench.Signals.ISignalBus)bus).Subscribe<BossDeathCelebratedSignal>(celebrated.Add);
            ((TravisRFrench.Signals.ISignalBus)bus).Publish(new DiedSignal { Target = health });

            yield return null;
            ((TravisRFrench.Signals.ISignalBus)bus).Publish(new RunEndedSignal { Outcome = RunOutcome.Death });
            yield return new WaitForSeconds(0.5f);

            Assert.That(celebrated, Is.Empty);

            if (root != null)
            {
                Object.Destroy(root);
            }

            Object.DestroyImmediate(timeline);
            Object.DestroyImmediate(complete);
            Object.DestroyImmediate(bus);
            yield return null;
        }

        private static TimelineAsset BuildTimeline(out SignalAsset complete)
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var scale = timeline.CreateTrack<TransformTweenTrack>(null, "Scale");
            var clip = scale.CreateDefaultClip();
            clip.start = 0d;
            clip.duration = 0.35d;
            ((TransformTweenClip)clip.asset).ConfigureForTests(
                TransformChannel.Scale,
                Vector3.one,
                new Vector3(1.4f, 1.4f, 1.4f),
                Ease.Linear,
                ValueMode.Absolute);

            complete = ScriptableObject.CreateInstance<SignalAsset>();
            var signals = timeline.CreateTrack<SignalTrack>(null, "Signals");
            var marker = signals.CreateMarker<SignalEmitter>(0.2d);
            marker.asset = complete;
            marker.emitOnce = true;
            return timeline;
        }

        private static void BindSignalTracks(PlayableDirector director, TimelineAsset timeline, SignalReceiver receiver)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is SignalTrack)
                {
                    director.SetGenericBinding(track, receiver);
                }
            }
        }

        private static TTrack FindTrack<TTrack>(TimelineAsset timeline) where TTrack : TrackAsset
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is TTrack typed)
                {
                    return typed;
                }
            }

            return null;
        }

        private static void SetObject(Object target, string fieldName, Object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
