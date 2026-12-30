using System.IO;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter
{
    /// <summary>
    /// Authors the player-defeat Timeline and wires it onto <c>PlayerCharacter.prefab</c>.
    /// The playable is the beat: the body shakes and sinks while it turns red and fades.
    /// The side-view camera stays; a signal at the end opens the run summary.
    /// </summary>
    public static class PlayerDefeatTimelineBuilder
    {
        public const string TimelinePath = "Assets/Runtime/Content/PlayerCharacter/Timeline/PlayerDefeat.playable";
        public const string SignalFolder = "Assets/Runtime/Content/PlayerCharacter/Timeline/Signals";
        public const string PlayerPrefabPath = "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab";
        public const string FadeMaterialPath = "Assets/Runtime/Content/PlayerCharacter/PlayerDeathFade.mat";
        public const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";

        public const double Duration = 2.4d;
        private static readonly Color LivingColor = new(0.18f, 0.42f, 0.9f, 1f);
        private static readonly Color DeathRed = new(1f, 0.08f, 0.05f, 1f);
        private static readonly Color FadedRed = new(1f, 0.08f, 0.05f, 0f);
        private static readonly Vector3 DefeatImpulse = new(0.45f, -1.2f, 0f);

        [MenuItem("Tools/Player/Build Defeat Timeline")]
        public static void Build()
        {
            EnsureFolder("Assets/Runtime/Content/PlayerCharacter/Timeline");
            EnsureFolder(SignalFolder);

            var impact = SaveSignal(SignalFolder + "/PlayerDefeatImpact.signal");
            var complete = SaveSignal(SignalFolder + "/PlayerDefeatComplete.signal");

            DeleteIfExists(TimelinePath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);
            BuildTimeline(timeline, impact, complete);
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();

            WirePlayerPrefab(timeline, impact, complete);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlayerDefeatTimeline] Built {TimelinePath} and wired {PlayerPrefabPath}.");
        }

        private static void BuildTimeline(TimelineAsset timeline, SignalAsset impact, SignalAsset complete)
        {
            var slide = timeline.CreateTrack<TransformTweenTrack>(null, "GFX Slide");
            AddTransform(
                slide,
                TransformChannel.Position,
                0.2d,
                Duration - 0.2d,
                Vector3.zero,
                new Vector3(0f, -1.2f, 0f),
                Ease.InQuad,
                "Sink");

            var shake = timeline.CreateTrack<TransformTweenTrack>(null, "GFX Shake");
            var shudder = ShakeCurve(cycles: 18);
            AddTransform(
                shake,
                TransformChannel.Position,
                0d,
                2.3d,
                new Vector3(-0.12f, -0.04f, 0f),
                new Vector3(0.12f, 0.04f, 0f),
                Ease.Custom,
                "Shake",
                BlendMode.Additive,
                shudder);
            AddTransform(
                shake,
                TransformChannel.Rotation,
                0d,
                2.3d,
                new Vector3(0f, 0f, -6f),
                new Vector3(0f, 0f, 6f),
                Ease.Custom,
                "Rock",
                BlendMode.Additive,
                shudder);

            var color = timeline.CreateTrack<RendererColorTweenTrack>(null, "GFX Color");
            AddColor(color, 0d, 0.25d, LivingColor, DeathRed, Ease.OutQuad, "Colorize");
            AddColor(color, 0.25d, 0.3d, DeathRed, DeathRed, Ease.Linear, "Hold red");
            AddColor(color, 0.55d, Duration - 0.55d, DeathRed, FadedRed, Ease.InOutSine, "Fade out");

            var signals = timeline.CreateTrack<SignalTrack>(null, "Defeat Signals");
            AddSignal(signals, impact, 0d, retroactive: true);
            AddSignal(signals, complete, 2.25d, retroactive: false);
        }

        private static void WirePlayerPrefab(TimelineAsset timeline, SignalAsset impact, SignalAsset complete)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                RemoveGenerated(root);

                var gfx = root.transform.Find("GFX");
                var capsule = gfx != null ? gfx.Find("Capsule") : null;
                if (gfx == null || capsule == null)
                {
                    throw new System.InvalidOperationException("Player prefab is missing GFX or Capsule.");
                }

                var bodyRenderer = capsule.GetComponent<Renderer>();
                if (bodyRenderer == null)
                {
                    throw new System.InvalidOperationException("Player Capsule is missing a Renderer.");
                }

                var director = root.AddComponent<PlayableDirector>();
                director.playableAsset = timeline;
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.None;
                BindTracks(director, timeline, gfx, bodyRenderer);

                var impulse = root.AddComponent<CinemachineImpulseSource>();
                impulse.ImpulseDefinition.ImpulseDuration = 0.4f;
                impulse.DefaultVelocity = DefeatImpulse;

                var sequence = root.AddComponent<PlayerDefeatSequence>();
                var sequenceObject = new SerializedObject(sequence);
                sequenceObject.FindProperty("director").objectReferenceValue = director;
                sequenceObject.FindProperty("healthBehaviour").objectReferenceValue = root.GetComponent<HealthBehaviour>();
                sequenceObject.FindProperty("signalBus").objectReferenceValue = LoadByGuid<ScriptableSignalBus>(SignalBusGuid);
                sequenceObject.FindProperty("impulseSource").objectReferenceValue = impulse;
                sequenceObject.FindProperty("bodyRenderer").objectReferenceValue = bodyRenderer;
                sequenceObject.FindProperty("deathFadeMaterial").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
                sequenceObject.FindProperty("gfxRoot").objectReferenceValue = gfx;
                sequenceObject.FindProperty("motor").objectReferenceValue = FindMotor(root);
                sequenceObject.FindProperty("defeatImpulseVelocity").vector3Value = DefeatImpulse;
                sequenceObject.ApplyModifiedPropertiesWithoutUndo();

                var receiver = root.AddComponent<SignalReceiver>();
                BindSignal(receiver, impact, sequence.PlayDefeatImpulse);
                BindSignal(receiver, complete, sequence.CompleteSequence);
                BindSignalTrack(director, timeline, receiver);

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Component FindMotor(GameObject root)
        {
            var components = root.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (component != null && component.GetType().Name == "KinematicCharacterMotor")
                {
                    return component;
                }
            }

            return null;
        }

        private static void BindTracks(
            PlayableDirector director,
            TimelineAsset timeline,
            Transform gfx,
            Renderer bodyRenderer)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                switch (track)
                {
                    case TransformTweenTrack:
                        director.SetGenericBinding(track, gfx);
                        break;
                    case RendererColorTweenTrack:
                        director.SetGenericBinding(track, bodyRenderer);
                        break;
                }
            }
        }

        private static void BindSignalTrack(PlayableDirector director, TimelineAsset timeline, SignalReceiver receiver)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is SignalTrack)
                {
                    director.SetGenericBinding(track, receiver);
                }
            }
        }

        private static void RemoveGenerated(GameObject root)
        {
            DestroyIfPresent<PlayerDefeatSequence>(root);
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
