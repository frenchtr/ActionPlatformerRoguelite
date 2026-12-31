using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using KinematicCharacterController;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class PlayerDefeatSequenceTests
    {
        [Test]
        public void PlayerDeath_StartsTheDirectorAndFreezesTheMotor()
        {
            var rig = Rig.Create(withTimeline: true);
            try
            {
                var gfxPosition = rig.Gfx.localPosition;
                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Publish(new DiedSignal { Target = rig.Health });

                Assert.That(rig.Completed, Is.Empty);
                Assert.That(rig.Sequence.IsPlaying, Is.True);
                Assert.That(rig.Director.time, Is.EqualTo(0d));
                Assert.That(rig.Director.state, Is.EqualTo(PlayState.Playing));
                Assert.That(rig.Motor.enabled, Is.False);
                Assert.That(rig.Renderer.sharedMaterial, Is.EqualTo(rig.FadeMaterial));

                // The color track writes this on material slot 0. The opaque body shader
                // ignores alpha, so a leftover block reads as a solid red capsule.
                var deathTint = new MaterialPropertyBlock();
                deathTint.SetColor("_BaseColor", new Color(1f, 0.08f, 0.05f, 0f));
                rig.Renderer.SetPropertyBlock(deathTint, 0);

                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Publish(new HealthResetSignal { Target = rig.Health });

                Assert.That(rig.Sequence.IsPlaying, Is.False);
                Assert.That(rig.Motor.enabled, Is.True);
                Assert.That(rig.Renderer.sharedMaterial, Is.EqualTo(rig.OriginalMaterial));
                Assert.That(rig.Gfx.localPosition, Is.EqualTo(gfxPosition));
                var cleared = new MaterialPropertyBlock();
                rig.Renderer.GetPropertyBlock(cleared, 0);
                Assert.That(cleared.isEmpty, Is.True);
            }
            finally
            {
                rig.Dispose();
            }
        }

        [Test]
        public void DirectorStoppedAtTimeZero_PublishesCompletion()
        {
            var rig = Rig.Create(withTimeline: true);
            try
            {
                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Publish(new DiedSignal { Target = rig.Health });
                Assert.That(rig.Completed, Is.Empty);
                Assert.That(rig.Director.time, Is.EqualTo(0d));

                // Stop() destroys the graph first, so the callback observes time 0.
                rig.NotifyDirectorStopped();

                Assert.That(rig.Completed.Count, Is.EqualTo(1));
                Assert.That(rig.Sequence.IsPlaying, Is.False);
            }
            finally
            {
                rig.Dispose();
            }
        }

        [Test]
        public void OtherDeath_DoesNotStartTheSequence()
        {
            var rig = Rig.Create(withTimeline: true);
            var other = new GameObject("Other");
            try
            {
                var otherHealth = other.AddComponent<HealthBehaviour>();
                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Publish(new DiedSignal { Target = otherHealth });

                Assert.That(rig.Completed, Is.Empty);
                Assert.That(rig.Sequence.IsPlaying, Is.False);
                Assert.That(rig.Motor.enabled, Is.True);
                Assert.That(rig.Renderer.sharedMaterial, Is.EqualTo(rig.OriginalMaterial));
            }
            finally
            {
                Object.DestroyImmediate(other);
                rig.Dispose();
            }
        }

        [Test]
        public void MissingTimeline_PublishesCompletionImmediately()
        {
            var rig = Rig.Create(withTimeline: false);
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("No defeat Timeline assigned"));
                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Publish(new DiedSignal { Target = rig.Health });

                Assert.That(rig.Completed.Count, Is.EqualTo(1));
                Assert.That(rig.Sequence.IsPlaying, Is.False);
                Assert.That(rig.Motor.enabled, Is.True);
            }
            finally
            {
                rig.Dispose();
            }
        }

        private sealed class Rig
        {
            public ScriptableSignalBus Bus { get; private set; }
            public GameObject Root { get; private set; }
            public HealthBehaviour Health { get; private set; }
            public PlayerDefeatSequence Sequence { get; private set; }
            public PlayableDirector Director { get; private set; }
            public KinematicCharacterMotor Motor { get; private set; }
            public Transform Gfx { get; private set; }
            public Renderer Renderer { get; private set; }
            public Material FadeMaterial { get; private set; }
            public Material OriginalMaterial { get; private set; }
            public List<PlayerDefeatCompletedSignal> Completed { get; } = new();

            public void NotifyDirectorStopped()
            {
                Invoke(this.Sequence, "OnDirectorStopped", this.Director);
            }
            private TimelineAsset timeline;

            public static Rig Create(bool withTimeline)
            {
                var rig = new Rig
                {
                    Bus = ScriptableObject.CreateInstance<ScriptableSignalBus>(),
                    FadeMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                        "Assets/Runtime/Content/PlayerCharacter/PlayerDeathFade.mat"),
                };

                rig.Root = new GameObject("PlayerDefeatTest");
                rig.Root.SetActive(false);
                rig.Root.AddComponent<CapsuleCollider>();

                var gfxObject = new GameObject("GFX");
                gfxObject.transform.SetParent(rig.Root.transform, false);
                gfxObject.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                rig.Gfx = gfxObject.transform;

                var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                capsule.name = "Capsule";
                capsule.transform.SetParent(gfxObject.transform, false);
                rig.Renderer = capsule.GetComponent<Renderer>();
                rig.OriginalMaterial = rig.Renderer.sharedMaterial;

                rig.Health = rig.Root.AddComponent<HealthBehaviour>();
                rig.Motor = rig.Root.AddComponent<KinematicCharacterMotor>();
                rig.Director = rig.Root.AddComponent<PlayableDirector>();
                rig.Director.playOnAwake = false;
                rig.Director.timeUpdateMode = DirectorUpdateMode.GameTime;
                rig.Director.extrapolationMode = DirectorWrapMode.None;

                if (withTimeline)
                {
                    rig.timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                    var slide = rig.timeline.CreateTrack<TransformTweenTrack>(null, "GFX Slide");
                    var clip = slide.CreateDefaultClip();
                    clip.start = 0d;
                    clip.duration = 1.5d;
                    ((TransformTweenClip)clip.asset).ConfigureForTests(
                        TransformChannel.Position,
                        Vector3.zero,
                        new Vector3(0f, -1.2f, 0f),
                        Ease.Linear,
                        ValueMode.Relative);
                    rig.Director.playableAsset = rig.timeline;
                    rig.Director.SetGenericBinding(slide, rig.Gfx);
                }

                rig.Sequence = rig.Root.AddComponent<PlayerDefeatSequence>();
                rig.Root.SetActive(true);

                // Awake already ran. Set the live fields, then re-enable so OnEnable subscribes.
                SetField(rig.Sequence, "director", rig.Director);
                SetField(rig.Sequence, "healthBehaviour", rig.Health);
                SetField(rig.Sequence, "signalBus", rig.Bus);
                SetField(rig.Sequence, "bodyRenderer", rig.Renderer);
                SetField(rig.Sequence, "deathFadeMaterial", rig.FadeMaterial);
                SetField(rig.Sequence, "gfxRoot", rig.Gfx);
                SetField(rig.Sequence, "motor", rig.Motor);
                Invoke(rig.Sequence, "OnDisable");
                Invoke(rig.Sequence, "OnEnable");

                ((TravisRFrench.Signals.ISignalBus)rig.Bus).Subscribe<PlayerDefeatCompletedSignal>(rig.Completed.Add);
                return rig;
            }

            private static void Invoke(Object target, string methodName, params object[] args)
            {
                var method = target.GetType().GetMethod(
                    methodName,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null, methodName);
                method.Invoke(target, args);
            }

            private static void SetField(Object target, string fieldName, Object value)
            {
                var field = target.GetType().GetField(
                    fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, fieldName);
                field.SetValue(target, value);
            }

            public void Dispose()
            {
                if (this.Root != null)
                {
                    Object.DestroyImmediate(this.Root);
                }

                if (this.timeline != null)
                {
                    Object.DestroyImmediate(this.timeline);
                }

                if (this.Bus != null)
                {
                    Object.DestroyImmediate(this.Bus);
                }
            }
        }
    }
}
