using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using PrimeTween;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class BossEncounterBuildUpTests
    {
        [UnityTest]
        public IEnumerator BuildUp_HoldsCombatAndInvulnerabilityUntilTheCompletionSignal()
        {
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.");

            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var started = new List<BossEncounterStartedSignal>();
            ((ISignalBus)bus).Subscribe<BossEncounterStartedSignal>(started.Add);

            var root = new GameObject("BossBuildUpTest");
            root.SetActive(false);
            var health = root.AddComponent<HealthBehaviour>();
            var combat = root.AddComponent<CombatProbe>();
            combat.enabled = true;

            var gfx = new GameObject("GFX").transform;
            gfx.SetParent(root.transform, false);

            var child = new GameObject("BossBuildUp");
            child.transform.SetParent(root.transform, false);
            var director = child.AddComponent<PlayableDirector>();
            var timeline = BuildTimeline(out var complete);
            director.playableAsset = timeline;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            director.extrapolationMode = DirectorWrapMode.None;
            director.SetGenericBinding(FindTrack<TransformTweenTrack>(timeline), gfx);

            var buildUp = child.AddComponent<BossEncounterBuildUp>();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var look = new GameObject("BuildUpShot");
            look.SetActive(false);
            look.transform.SetParent(child.transform, false);
            SetField(buildUp, "inputGate", gate);
            SetField(buildUp, "lookCamera", look);
            var receiver = child.AddComponent<SignalReceiver>();
            var reaction = new UnityEvent();
            reaction.AddListener(buildUp.CompleteBuildUp);
            receiver.AddReaction(complete, reaction);

            var activator = root.AddComponent<BossEncounterActivator>();
            SetField(activator, "signalBus", bus);
            SetField(activator, "combatBehaviours", new Behaviour[] { combat });

            root.SetActive(true);
            yield return null;

            Assert.That(started, Has.Count.EqualTo(1));
            Assert.That(combat.enabled, Is.False);
            Assert.That(health.Health.IsInvulnerable, Is.True);
            Assert.That(health.Health.IsInvulnerabilityLatched, Is.False);
            Assert.That(director.state, Is.EqualTo(PlayState.Playing));
            Assert.That(gate.IsLocked, Is.True);
            Assert.That(look.activeSelf, Is.True);

            var replayCount = 0;
            buildUp.Play(() => replayCount++);
            yield return null;

            Assert.That(replayCount, Is.EqualTo(0));
            Assert.That(combat.enabled, Is.False);
            Assert.That(health.Health.IsInvulnerable, Is.True);

            gfx.localPosition = new Vector3(0f, 4f, 0f);

            // Timeline does not emit signals while scrubbing, and this player does not
            // tick playback. CompleteBuildUp is the signal the playable is wired to.
            buildUp.CompleteBuildUp();
            yield return null;

            Assert.That(combat.enabled, Is.True);
            Assert.That(health.Health.IsInvulnerable, Is.False);
            Assert.That(health.Health.IsInvulnerabilityLatched, Is.False);
            Assert.That(started, Has.Count.EqualTo(1));
            Assert.That(gate.IsLocked, Is.False);
            Assert.That(look.activeSelf, Is.False);
            Assert.That(gfx.localPosition, Is.EqualTo(Vector3.zero));

            buildUp.Play(() => replayCount++);
            yield return null;

            Assert.That(replayCount, Is.EqualTo(0));
            Assert.That(combat.enabled, Is.True);
            Assert.That(health.Health.IsInvulnerable, Is.False);

            Object.Destroy(root);
            Object.DestroyImmediate(timeline);
            Object.DestroyImmediate(complete);
            Object.DestroyImmediate(bus);
            Object.DestroyImmediate(gate);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BuildUp_StartsCombatWhenTheTimelineEndsWithoutTheSignal()
        {
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.");

            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var root = new GameObject("BossBuildUpWatchdog");
            root.SetActive(false);
            var health = root.AddComponent<HealthBehaviour>();
            var combat = root.AddComponent<CombatProbe>();
            combat.enabled = true;

            var gfx = new GameObject("GFX").transform;
            gfx.SetParent(root.transform, false);

            var child = new GameObject("BossBuildUp");
            child.transform.SetParent(root.transform, false);
            var director = child.AddComponent<PlayableDirector>();
            var timeline = BuildTimeline(out var complete, 0.25d);
            director.playableAsset = timeline;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            director.extrapolationMode = DirectorWrapMode.None;
            director.SetGenericBinding(FindTrack<TransformTweenTrack>(timeline), gfx);
            child.AddComponent<BossEncounterBuildUp>();

            var activator = root.AddComponent<BossEncounterActivator>();
            SetField(activator, "signalBus", bus);
            SetField(activator, "combatBehaviours", new Behaviour[] { combat });

            root.SetActive(true);
            yield return new WaitForSeconds(1f);

            Assert.That(combat.enabled, Is.True);
            Assert.That(health.Health.IsInvulnerable, Is.False);

            Object.Destroy(root);
            Object.DestroyImmediate(timeline);
            Object.DestroyImmediate(complete);
            Object.DestroyImmediate(bus);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MissingTimeline_StartsCombatWithoutLeavingTheBossInvulnerable()
        {
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.");
            LogAssert.Expect(
                LogType.Error,
                new Regex("No build-up Timeline assigned"));

            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var root = new GameObject("BossBuildUpMissing");
            root.SetActive(false);
            var health = root.AddComponent<HealthBehaviour>();
            var combat = root.AddComponent<CombatProbe>();
            combat.enabled = true;

            var child = new GameObject("BossBuildUp");
            child.transform.SetParent(root.transform, false);
            var director = child.AddComponent<PlayableDirector>();
            director.playableAsset = null;
            director.playOnAwake = false;
            child.AddComponent<BossEncounterBuildUp>();

            var activator = root.AddComponent<BossEncounterActivator>();
            SetField(activator, "signalBus", bus);
            SetField(activator, "combatBehaviours", new Behaviour[] { combat });

            root.SetActive(true);
            yield return null;

            Assert.That(combat.enabled, Is.True);
            Assert.That(health.Health, Is.Not.Null);
            Assert.That(health.Health.IsInvulnerable, Is.False);
            Assert.That(health.Health.IsInvulnerabilityLatched, Is.False);

            Object.Destroy(root);
            Object.DestroyImmediate(bus);
            yield return null;
        }

        private static TimelineAsset BuildTimeline(out SignalAsset complete, double duration = 3d)
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var scale = timeline.CreateTrack<TransformTweenTrack>(null, "Scale");
            var clip = scale.CreateDefaultClip();
            clip.start = 0d;
            clip.duration = duration;
            ((TransformTweenClip)clip.asset).ConfigureForTests(
                TransformChannel.Scale,
                Vector3.one,
                new Vector3(1.2f, 1.2f, 1.2f),
                Ease.Linear,
                ValueMode.Absolute);

            complete = ScriptableObject.CreateInstance<SignalAsset>();
            var signals = timeline.CreateTrack<SignalTrack>(null, "Signals");
            var marker = signals.CreateMarker<SignalEmitter>(0.2d);
            marker.asset = complete;
            marker.emitOnce = true;
            return timeline;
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

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class CombatProbe : MonoBehaviour
        {
        }
    }
}
