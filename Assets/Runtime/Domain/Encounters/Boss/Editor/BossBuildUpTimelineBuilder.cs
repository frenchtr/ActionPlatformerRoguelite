using System.IO;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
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
    /// Authors the boss build-up Timeline and wires a second director onto <c>Boss.prefab</c>.
    /// Does not touch the death Timeline or its director.
    /// </summary>
    public static class BossBuildUpTimelineBuilder
    {
        public const string TimelinePath = "Assets/Runtime/Content/Encounters/Boss/Timeline/BossBuildUp.playable";
        public const string SignalPath = "Assets/Runtime/Content/Encounters/Boss/Timeline/Signals/BossBuildUpComplete.signal";
        public const string BossPrefabPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";
        public const string ChildName = "BossBuildUp";
        public const string ShotName = "BuildUpShot";
        public const int ShotPriority = 100;
        public const string GameplayCameraPath = "Assets/Runtime/Content/Players/DefaultVirtualCamera.prefab";
        public const string InputGatePath = "Assets/Runtime/Content/Players/Gameplay Input Gate.asset";

        private const double Duration = 6d;
        private const double CompleteTime = 5.95d;
        private static readonly Color LivingColor = new(0.55f, 0.18f, 0.22f, 1f);
        private static readonly Color DreadColor = new(0.08f, 0.02f, 0.03f, 1f);
        private static readonly Vector3 LoomOffset = new(0f, 0.35f, 0f);

        [MenuItem("Tools/Boss/Build Build-Up Timeline")]
        public static void Build()
        {
            EnsureFolder("Assets/Runtime/Content/Encounters/Boss/Timeline");
            EnsureFolder("Assets/Runtime/Content/Encounters/Boss/Timeline/Signals");

            var complete = SaveSignal(SignalPath);

            DeleteIfExists(TimelinePath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);
            BuildTimeline(timeline, complete);
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();

            WireBossPrefab(timeline, complete);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BossBuildUpTimeline] Built {TimelinePath} and wired {BossPrefabPath}.");
        }

        private static void BuildTimeline(TimelineAsset timeline, SignalAsset complete)
        {
            var loom = timeline.CreateTrack<TransformTweenTrack>(null, "GFX Loom");
            AddTransform(
                loom,
                TransformChannel.Position,
                0d,
                4.4d,
                Vector3.zero,
                LoomOffset,
                Ease.OutCubic,
                "Rise");
            AddTransform(
                loom,
                TransformChannel.Position,
                4.4d,
                Duration - 4.4d,
                LoomOffset,
                Vector3.zero,
                Ease.InOutSine,
                "Settle");

            var color = timeline.CreateTrack<RendererColorTweenTrack>(null, "GFX Color");
            AddColor(color, 0d, 2.2d, LivingColor, DreadColor, Ease.InOutSine, "Darken");
            AddColor(color, 2.2d, 3.4d, DreadColor, DreadColor, Ease.Linear, "Hold dread");
            AddColor(color, 5.6d, Duration - 5.6d, DreadColor, LivingColor, Ease.OutQuad, "Return");

            var signals = timeline.CreateTrack<SignalTrack>(null, "Build-Up Signals");
            AddSignal(signals, complete, CompleteTime, retroactive: false);
        }

        private static void WireBossPrefab(TimelineAsset timeline, SignalAsset complete)
        {
            var root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                var gfx = root.transform.Find("GFX");
                if (gfx == null)
                {
                    throw new System.InvalidOperationException("Boss prefab is missing GFX.");
                }

                var existing = root.transform.Find(ChildName);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                var child = new GameObject(ChildName);
                child.transform.SetParent(root.transform, false);

                var director = child.AddComponent<PlayableDirector>();
                director.playableAsset = timeline;
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.None;
                BindTracks(director, timeline, gfx);

                var shot = CreateLookShot(child.transform, root.transform, gfx);

                var buildUp = child.AddComponent<BossEncounterBuildUp>();
                var buildUpObject = new SerializedObject(buildUp);
                buildUpObject.FindProperty("director").objectReferenceValue = director;
                buildUpObject.FindProperty("healthBehaviour").objectReferenceValue =
                    root.GetComponent<HealthBehaviour>();
                buildUpObject.FindProperty("lookCamera").objectReferenceValue = shot;
                buildUpObject.FindProperty("inputGate").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameplayInputGate>(InputGatePath);
                buildUpObject.ApplyModifiedPropertiesWithoutUndo();

                var receiver = child.AddComponent<SignalReceiver>();
                BindSignal(receiver, complete, buildUp.CompleteBuildUp);

                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateLookShot(Transform parent, Transform boss, Transform gfx)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayCameraPath);
            var shot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            shot.name = ShotName;
            shot.transform.SetParent(parent, false);
            PrefabUtility.UnpackPrefabInstance(shot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            shot.transform.localPosition = new Vector3(0f, 4.41f, -13.91f);
            shot.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            shot.transform.localScale = Vector3.one;

            var camera = shot.GetComponent<CinemachineCamera>();
            camera.Follow = boss;
            camera.LookAt = gfx;
            camera.Priority = ShotPriority;

            var composer = shot.GetComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 14f;
            composer.Damping = new Vector3(0.15f, 0.15f, 0.15f);
            composer.TargetOffset = new Vector3(0f, 1.5f, 0f);
            composer.CenterOnActivate = true;

            // The gameplay camera prefab broadcasts combat shakes. A second
            // ScreenShakeBehaviour would double those impulses for the whole fight.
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

            shot.SetActive(false);
            return shot;
        }

        private static void BindTracks(PlayableDirector director, TimelineAsset timeline, Transform gfx)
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
                }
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
            string label)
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
                ValueMode.Relative);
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
