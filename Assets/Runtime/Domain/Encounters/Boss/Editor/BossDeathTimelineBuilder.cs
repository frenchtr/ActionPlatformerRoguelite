using System.IO;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Encounters.Boss
{
    /// <summary>
    /// Authors the boss-death Timeline and wires it onto <c>Boss.prefab</c>.
    /// The playable is the beat: the body shakes and sinks through the floor while it
    /// turns red and fades, plus a Cinemachine shot and signals for impulse, audio,
    /// and the offering handoff.
    /// </summary>
    public static class BossDeathTimelineBuilder
    {
        public const string TimelinePath = "Assets/Runtime/Content/Encounters/Boss/Timeline/BossDeath.playable";
        public const string SignalFolder = "Assets/Runtime/Content/Encounters/Boss/Timeline/Signals";
        public const string StingCuePath = "Assets/Runtime/Content/Audio/Cues/Boss Death Sting.asset";
        public const string ImpactCuePath = "Assets/Runtime/Content/Audio/Cues/Impact Slam.asset";
        public const string StingClipPath = "Assets/Runtime/Content/Audio/Clips/Combat/boss_sting_01.ogg";
        public const string BossPrefabPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";
        public const string FadeMaterialPath = "Assets/Runtime/Content/Encounters/Boss/BossDeathFade.mat";
        public const string GameplayCameraPath = "Assets/Runtime/Content/Players/DefaultVirtualCamera.prefab";
        public const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        public const string AudioServiceGuid = "fd6913b31ad449bdaedb2e2719c1d08a";

        private const double Duration = 2.6d;
        private static readonly Color LivingColor = new(0.55f, 0.18f, 0.22f, 1f);
        private static readonly Color DeathRed = new(1f, 0.08f, 0.05f, 1f);
        private static readonly Color FadedRed = new(1f, 0.08f, 0.05f, 0f);

        [MenuItem("Tools/Boss/Build Death Timeline")]
        public static void Build()
        {
            EnsureFolder("Assets/Runtime/Content/Encounters/Boss/Timeline");
            EnsureFolder(SignalFolder);

            var impact = SaveSignal(SignalFolder + "/BossDeathImpact.signal");
            var sting = SaveSignal(SignalFolder + "/BossDeathSting.signal");
            var bodyFall = SaveSignal(SignalFolder + "/BossDeathBodyFall.signal");
            var complete = SaveSignal(SignalFolder + "/BossDeathComplete.signal");
            var stingCue = EnsureStingCue();
            var impactCue = AssetDatabase.LoadAssetAtPath<SoundCue>(ImpactCuePath);

            DeleteIfExists(TimelinePath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);
            BuildTimeline(timeline, impact, sting, bodyFall, complete);
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();

            WireBossPrefab(timeline, impact, sting, bodyFall, complete, impactCue, stingCue);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BossDeathTimeline] Built {TimelinePath} and wired {BossPrefabPath}.");
        }

        private static void BuildTimeline(
            TimelineAsset timeline,
            SignalAsset impact,
            SignalAsset sting,
            SignalAsset bodyFall,
            SignalAsset complete)
        {
            var slide = timeline.CreateTrack<TransformTweenTrack>(null, "GFX Slide");
            AddTransform(
                slide,
                TransformChannel.Position,
                0.2d,
                Duration - 0.2d,
                Vector3.zero,
                new Vector3(0f, -2.1f, 0f),
                Ease.InQuad,
                "Sink");

            var shake = timeline.CreateTrack<TransformTweenTrack>(null, "GFX Shake");
            var shudder = ShakeCurve(cycles: 20);
            AddTransform(
                shake,
                TransformChannel.Position,
                0d,
                2.5d,
                new Vector3(-0.18f, -0.055f, 0f),
                new Vector3(0.18f, 0.055f, 0f),
                Ease.Custom,
                "Shake",
                BlendMode.Additive,
                shudder);
            AddTransform(
                shake,
                TransformChannel.Rotation,
                0d,
                2.5d,
                new Vector3(0f, 0f, -8f),
                new Vector3(0f, 0f, 8f),
                Ease.Custom,
                "Rock",
                BlendMode.Additive,
                shudder);

            var color = timeline.CreateTrack<RendererColorTweenTrack>(null, "GFX Color");
            AddColor(color, 0d, 0.3d, LivingColor, DeathRed, Ease.OutQuad, "Colorize");
            AddColor(color, 0.3d, 0.4d, DeathRed, DeathRed, Ease.Linear, "Hold red");
            AddColor(color, 0.7d, Duration - 0.7d, DeathRed, FadedRed, Ease.InOutSine, "Fade out");

            var shotTrack = timeline.CreateTrack<CinemachineTrack>(null, "Death Shot");
            var shotClip = shotTrack.CreateClip<CinemachineShot>();
            shotClip.start = 0d;
            shotClip.duration = Duration;
            shotClip.displayName = "Close side shot";
            var shot = (CinemachineShot)shotClip.asset;
            shot.DisplayName = "Boss death";

            var telegraph = timeline.CreateTrack<ActivationTrack>(null, "Hide Telegraph");
            telegraph.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;

            var signals = timeline.CreateTrack<SignalTrack>(null, "Death Signals");
            AddSignal(signals, impact, 0d, retroactive: true);
            AddSignal(signals, sting, 0.45d, retroactive: false);
            AddSignal(signals, bodyFall, 1.05d, retroactive: false);
            AddSignal(signals, complete, 2.45d, retroactive: false);
        }

        private static void WireBossPrefab(
            TimelineAsset timeline,
            SignalAsset impact,
            SignalAsset sting,
            SignalAsset bodyFall,
            SignalAsset complete,
            SoundCue impactCue,
            SoundCue stingCue)
        {
            var root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                RemoveGenerated(root);

                var gfx = root.transform.Find("GFX");
                var telegraph = root.transform.Find("TelegraphVisual");
                if (gfx == null || telegraph == null)
                {
                    throw new System.InvalidOperationException("Boss prefab is missing GFX or TelegraphVisual.");
                }

                var shotObject = CreateDeathShot(root.transform, gfx);
                var director = root.AddComponent<PlayableDirector>();
                director.playableAsset = timeline;
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.None;

                BindTracks(director, timeline, gfx, telegraph.gameObject, shotObject.GetComponent<CinemachineCamera>());

                var impulse = root.AddComponent<CinemachineImpulseSource>();
                impulse.ImpulseDefinition.ImpulseDuration = 0.32f;
                impulse.DefaultVelocity = new Vector3(0.35f, 1.15f, 0f);

                var celebration = root.AddComponent<BossDeathCelebration>();
                var celebrationObject = new SerializedObject(celebration);
                celebrationObject.FindProperty("director").objectReferenceValue = director;
                celebrationObject.FindProperty("enemyDeath").objectReferenceValue = root.GetComponent<EnemyDeath>();
                celebrationObject.FindProperty("healthBehaviour").objectReferenceValue = root.GetComponent<HealthBehaviour>();
                celebrationObject.FindProperty("signalBus").objectReferenceValue = LoadByGuid<ScriptableSignalBus>(SignalBusGuid);
                celebrationObject.FindProperty("audioService").objectReferenceValue = LoadByGuid<ScriptableAudioService>(AudioServiceGuid);
                celebrationObject.FindProperty("impulseSource").objectReferenceValue = impulse;
                celebrationObject.FindProperty("killingBlowCue").objectReferenceValue = impactCue;
                celebrationObject.FindProperty("bodyFallCue").objectReferenceValue = impactCue;
                celebrationObject.FindProperty("deathStingCue").objectReferenceValue = stingCue;
                celebrationObject.FindProperty("bodyRenderer").objectReferenceValue = gfx.GetComponent<Renderer>();
                celebrationObject.FindProperty("deathFadeMaterial").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
                celebrationObject.ApplyModifiedPropertiesWithoutUndo();

                var receiver = root.AddComponent<SignalReceiver>();
                BindSignal(receiver, impact, celebration.PlayKillingBlow);
                BindSignal(receiver, sting, celebration.PlayDeathSting);
                BindSignal(receiver, bodyFall, celebration.PlayBodyFall);
                BindSignal(receiver, complete, celebration.CompleteCelebration);

                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateDeathShot(Transform boss, Transform gfx)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayCameraPath);
            var shot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            shot.name = "DeathShot";
            shot.transform.SetParent(boss, false);
            PrefabUtility.UnpackPrefabInstance(shot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            shot.transform.localPosition = new Vector3(0.35f, 3.5f, -11f);
            shot.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            shot.transform.localScale = Vector3.one;

            var camera = shot.GetComponent<CinemachineCamera>();
            camera.Follow = boss;
            camera.LookAt = gfx;
            camera.Priority = -10;
            var lens = camera.Lens;
            lens.FieldOfView = 42f;
            lens.OrthographicSize = 4.4f;
            camera.Lens = lens;

            var composer = shot.GetComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 9.5f;
            composer.Damping = new Vector3(0.35f, 0.25f, 0.35f);
            composer.TargetOffset = new Vector3(0f, 1.35f, 0f);
            composer.CenterOnActivate = true;
            var composition = composer.Composition;
            composition.ScreenPosition = new Vector2(0.06f, 0.1f);
            composer.Composition = composition;

            var listener = shot.GetComponent<CinemachineImpulseListener>();
            if (listener != null)
            {
                listener.Gain = 1f;
            }

            // The gameplay camera prefab also broadcasts combat shakes. A second
            // ScreenShakeBehaviour on the death shot would double those impulses
            // for the whole fight. The celebration owns the death impulse source.
            var shake = shot.GetComponent<ScreenShakeBehaviour>();
            if (shake != null)
            {
                Object.DestroyImmediate(shake);
            }

            var cameraImpulse = shot.GetComponent<CinemachineImpulseSource>();
            if (cameraImpulse != null)
            {
                Object.DestroyImmediate(cameraImpulse);
            }

            return shot;
        }

        private static void BindTracks(
            PlayableDirector director,
            TimelineAsset timeline,
            Transform gfx,
            GameObject telegraph,
            CinemachineCamera deathCamera)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                switch (track)
                {
                    case TransformTweenTrack:
                        director.SetGenericBinding(track, gfx);
                        break;
                    case RendererColorTweenTrack:
                        director.SetGenericBinding(track, gfx.GetComponent<Renderer>());
                        break;
                    case ActivationTrack:
                        director.SetGenericBinding(track, telegraph);
                        break;
                    case CinemachineTrack:
                        BindShot(director, track, deathCamera);
                        break;
                }
            }
        }

        private static void BindShot(PlayableDirector director, TrackAsset track, CinemachineCamera deathCamera)
        {
            foreach (var clip in track.GetClips())
            {
                if (clip.asset is not CinemachineShot shot)
                {
                    continue;
                }

                var exposedName = GUID.Generate().ToString();
                shot.VirtualCamera.exposedName = new PropertyName(exposedName);
                director.SetReferenceValue(shot.VirtualCamera.exposedName, deathCamera);
                EditorUtility.SetDirty(shot);
            }
        }

        private static void RemoveGenerated(GameObject root)
        {
            var shot = root.transform.Find("DeathShot");
            if (shot != null)
            {
                Object.DestroyImmediate(shot.gameObject);
            }

            DestroyIfPresent<BossDeathCelebration>(root);
            DestroyIfPresent<PlayableDirector>(root);
            DestroyIfPresent<SignalReceiver>(root);
            DestroyIfPresent<CinemachineImpulseSource>(root);
        }

        private static void DestroyIfPresent<T>(GameObject root) where T : Component
        {
            var component = root.GetComponent<T>();
            if (component != null)
            {
                Object.DestroyImmediate(component);
            }
        }

        private static void AddTransform(
            TransformTweenTrack track,
            TransformChannel channel,
            double start,
            double duration,
            Vector3 from,
            Vector3 to,
            Ease ease,
            string label,
            BlendMode blendMode = BlendMode.Override,
            AnimationCurve curve = null)
        {
            var clip = track.CreateDefaultClip();
            clip.start = start;
            clip.duration = duration;
            clip.displayName = label;
            ((TransformTweenClip)clip.asset).ConfigureForTests(
                channel,
                from,
                to,
                ease,
                ValueMode.Relative,
                blendMode,
                curve);
        }

        /// <summary>
        /// Normalized 0–1 shake. Value 0.5 is the rest offset so the clip does not pop at the ends.
        /// </summary>
        private static AnimationCurve ShakeCurve(int cycles)
        {
            var samples = cycles * 4;
            var keys = new Keyframe[samples + 1];
            for (var i = 0; i <= samples; i++)
            {
                var t = i / (float)samples;
                var wave = Mathf.Sin(t * cycles * Mathf.PI * 2f);
                keys[i] = new Keyframe(t, 0.5f + (0.5f * wave));
            }

            return new AnimationCurve(keys);
        }

        private static void AddColor(
            RendererColorTweenTrack track,
            double start,
            double duration,
            Color from,
            Color to,
            Ease ease,
            string label)
        {
            var clip = track.CreateDefaultClip();
            clip.start = start;
            clip.duration = duration;
            clip.displayName = label;
            ((RendererColorTweenClip)clip.asset).ConfigureForTests(from, to, ease);
        }

        private static void AddSignal(SignalTrack track, SignalAsset asset, double time, bool retroactive)
        {
            var marker = track.CreateMarker<SignalEmitter>(time);
            marker.asset = asset;
            marker.retroactive = retroactive;
            marker.emitOnce = true;
            marker.name = asset.name;
        }

        private static void BindSignal(SignalReceiver receiver, SignalAsset asset, UnityAction action)
        {
            var reaction = new UnityEvent();
            UnityEventTools.AddPersistentListener(reaction, action);
            receiver.AddReaction(asset, reaction);
        }

        private static SignalAsset SaveSignal(string path)
        {
            DeleteIfExists(path);
            var signal = ScriptableObject.CreateInstance<SignalAsset>();
            AssetDatabase.CreateAsset(signal, path);
            return signal;
        }

        private static SoundCue EnsureStingCue()
        {
            var existing = AssetDatabase.LoadAssetAtPath<SoundCue>(StingCuePath);
            if (existing != null)
            {
                return existing;
            }

            var cue = ScriptableObject.CreateInstance<SoundCue>();
            var serialized = new SerializedObject(cue);
            serialized.FindProperty("bus").enumValueIndex = (int)AudioBus.Stinger;
            serialized.FindProperty("resource").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(StingClipPath);
            serialized.FindProperty("voiceCap").intValue = 1;
            serialized.FindProperty("minInterval").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(cue, StingCuePath);
            return cue;
        }

        private static T LoadByGuid<T>(string guid) where T : Object
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static void DeleteIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
