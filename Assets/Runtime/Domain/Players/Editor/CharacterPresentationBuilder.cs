using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Players
{
    /// <summary>
    /// Puts a humanoid visual on the horde, elite, and boss, driven by the shared player
    /// controller. Each body keeps an override only for the swings that should read as its own.
    /// </summary>
    public static class CharacterPresentationBuilder
    {
        private const string GoblinWarrior = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Goblin_Warrior_Male_01.prefab";
        private const string GoblinWarChief = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Goblin_WarChief_01.prefab";
        private const string RockGolem = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Rock_Golem_01.prefab";

        public static void WireAll(AnimatorController controller)
        {
            var shared = ReadSharedTuning();
            Wire(
                controller,
                "Assets/Runtime/Content/Enemies/MeleeEnemy.prefab",
                GoblinWarrior,
                "Assets/Runtime/Content/Enemies/MeleeEnemy.overrideController",
                "Knight@Attack2_S.FBX",
                CharacterAnimationPose.DeathPoseHold,
                shared,
                rebindDeathColor: false);
            Wire(
                controller,
                "Assets/Runtime/Content/Encounters/Elite/Elite.prefab",
                GoblinWarChief,
                "Assets/Runtime/Content/Encounters/Elite/Elite.overrideController",
                "Knight@Attack3_S.FBX",
                CharacterAnimationPose.DeathPoseHold,
                shared,
                rebindDeathColor: false);
            Wire(
                controller,
                "Assets/Runtime/Content/Encounters/Boss/Boss.prefab",
                RockGolem,
                "Assets/Runtime/Content/Encounters/Boss/Boss.overrideController",
                "Knight@SpecialAttack2_S.FBX",
                0f,
                shared,
                rebindDeathColor: true);
        }

        private static void Wire(
            AnimatorController controller,
            string prefabPath,
            string characterPath,
            string overridePath,
            string attackFragment,
            float deathPoseSeconds,
            SharedTuning shared,
            bool rebindDeathColor)
        {
            var characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(characterPath);
            if (characterPrefab == null)
            {
                Debug.LogError($"[CharacterPresentation] Missing visual '{characterPath}'.");
                return;
            }

            var attack = PlayerAnimatorBuilder.FindImportedClip(attackFragment);
            if (attack == null)
            {
                Debug.LogError($"[CharacterPresentation] Missing attack clip '{attackFragment}'.");
                return;
            }

            var over = PlayerAnimatorBuilder.CreateOverride(controller, overridePath, attack);
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var gfx = root.transform.Find("GFX");
                if (gfx == null)
                {
                    Debug.LogError($"[CharacterPresentation] {prefabPath} has no GFX.");
                    return;
                }

                var unityAnimator = FindCharacterAnimator(gfx);
                Transform visual = null;
                var fitted = 1f;
                var height = CapsuleHeight(root);
                if (unityAnimator == null)
                {
                    var spawned = SpawnVisual(root, gfx, characterPrefab, out visual, out fitted, out height);
                    unityAnimator = spawned;
                }

                if (unityAnimator == null)
                {
                    Debug.LogError($"[CharacterPresentation] {characterPath} has no Animator.");
                    return;
                }

                PlayerAnimatorBuilder.DisableRootMotion(unityAnimator);
                unityAnimator.runtimeAnimatorController = over;
                unityAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var skinRoot = visual != null ? visual : unityAnimator.transform;
                var meshes = ActiveSkins(skinRoot, out var primary);
                var hitFlash = root.GetComponent<DamageHitFlash>();
                if (hitFlash != null)
                {
                    AssignRenderers(hitFlash, "renderers", DamageHitFlash.Collect(hitFlash));
                }
                AssignRenderers(root.GetComponent<AttackActiveFeedback>(), "bodyRenderers", meshes);
                if (rebindDeathColor)
                {
                    RebindDeathColor(root, primary);
                }

                var death = root.GetComponent<EnemyDeath>();
                if (death != null)
                {
                    var deathObject = new SerializedObject(death);
                    deathObject.FindProperty("deathPoseSeconds").floatValue = deathPoseSeconds;
                    deathObject.ApplyModifiedPropertiesWithoutUndo();
                }

                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
                var pose = root.GetComponent<AiCharacterPoseSource>();
                if (pose == null)
                {
                    pose = root.AddComponent<AiCharacterPoseSource>();
                }

                var poseScript = MonoScript.FromMonoBehaviour(pose);
                if (poseScript != null)
                {
                    var poseObject = new SerializedObject(pose);
                    poseObject.FindProperty("m_Script").objectReferenceValue = poseScript;
                    poseObject.ApplyModifiedPropertiesWithoutUndo();
                }

                var characterAnimator = root.GetComponent<CharacterAnimator>();
                if (characterAnimator == null)
                {
                    characterAnimator = root.AddComponent<CharacterAnimator>();
                }

                var serialized = new SerializedObject(characterAnimator);
                serialized.FindProperty("animator").objectReferenceValue = unityAnimator;
                serialized.FindProperty("motor").objectReferenceValue = root.GetComponent<KinematicCharacterMotor>();
                serialized.FindProperty("movement").objectReferenceValue = root.GetComponent<CharacterMovementController>();
                var yawRoot = YawRoot(root, visual, unityAnimator);
                if (yawRoot != null)
                {
                    serialized.FindProperty("visualRoot").objectReferenceValue = yawRoot;
                }

                AssignFootsteps(serialized);
                serialized.FindProperty("runReferenceSpeed").floatValue = shared.RunReferenceSpeed;
                serialized.FindProperty("dashClipLength").floatValue = shared.DashClipLength;
                serialized.FindProperty("swingStrikeTime").floatValue = PlayerAnimatorBuilder.ClipStrikeTime(attack);
                serialized.FindProperty("swingWindowSeconds").floatValue = CharacterAnimationPose.ActiveDuration;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var movement = root.GetComponent<CharacterMovementController>();
                if (movement != null)
                {
                    var movementObject = new SerializedObject(movement);
                    var turnClip = PlayerAnimatorBuilder.FindImportedClip("Armed-Turn-Left-180");
                    movementObject.FindProperty("turnaroundSeconds").floatValue = turnClip != null
                        ? turnClip.length
                        : CharacterAnimationPose.TurnaroundSeconds;
                    movementObject.FindProperty("yawFacing").boolValue = true;
                    movementObject.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log(
                    $"[CharacterPresentation] {prefabPath} uses {over.name}. "
                    + $"attack={attack.name} scale={fitted:0.00} height={height:0.00}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RebindDeathColor(GameObject root, Renderer primary)
        {
            if (primary == null)
            {
                return;
            }

            var celebration = root.GetComponent<BossDeathCelebration>();
            if (celebration != null)
            {
                var serialized = new SerializedObject(celebration);
                serialized.FindProperty("bodyRenderer").objectReferenceValue = primary;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var directors = root.GetComponentsInChildren<PlayableDirector>(true);
            for (var i = 0; i < directors.Length; i++)
            {
                var director = directors[i];
                if (director.playableAsset is not TimelineAsset timeline)
                {
                    continue;
                }

                foreach (var track in timeline.GetOutputTracks())
                {
                    if (track is RendererColorTweenTrack)
                    {
                        director.SetGenericBinding(track, primary);
                    }
                }
            }
        }

        private static Transform YawRoot(GameObject root, Transform spawnedVisual, Animator unityAnimator)
        {
            if (spawnedVisual != null)
            {
                return spawnedVisual;
            }

            if (unityAnimator == null)
            {
                return null;
            }

            var movement = root.GetComponent<CharacterMovementController>();
            var meshRoot = movement != null
                ? new SerializedObject(movement).FindProperty("meshRoot").objectReferenceValue as Transform
                : null;
            return unityAnimator.transform;
        }

        private static Animator FindCharacterAnimator(Transform gfx)
        {
            var animators = gfx.GetComponentsInChildren<Animator>(true);
            for (var i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null && animators[i].avatar != null)
                {
                    return animators[i];
                }
            }

            return null;
        }

        private static Animator SpawnVisual(
            GameObject root,
            Transform gfx,
            GameObject characterPrefab,
            out Transform visual,
            out float fitted,
            out float height)
        {
            var existing = gfx.Find("Visual");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var visualObject = new GameObject("Visual");
            visual = visualObject.transform;
            visual.SetParent(gfx, false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, visual);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            SetLayer(visual, root.layer);
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            var bones = visual.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < bones.Length; i++)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(bones[i].gameObject);
            }

            height = CapsuleHeight(root);
            var bounds = RendererBounds(visual);
            fitted = 1f;
            if (bounds.size.y > 0.01f && height > 0.01f)
            {
                fitted = height / bounds.size.y;
                instance.transform.localScale = Vector3.one * fitted;
                bounds = RendererBounds(visual);
                var lift = root.transform.position.y - bounds.min.y;
                instance.transform.position += new Vector3(0f, lift, 0f);
            }

            visual.localRotation = Quaternion.Euler(0f, CharacterAnimationPose.VisualYaw(1), 0f);
            HideCapsule(gfx);
            return instance.GetComponentInChildren<Animator>(true);
        }

        internal static void AssignFootsteps(SerializedObject serialized)
        {
            serialized.FindProperty("footstepAudio").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ScriptableAudioService>(
                    "Assets/Runtime/Content/Audio/Scriptable Audio Service.asset");
            serialized.FindProperty("footstepCue").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Footstep.asset");
        }

        private static void HideCapsule(Transform gfx)
        {
            var capsule = gfx.Find("Capsule");
            if (capsule == null)
            {
                return;
            }

            var renderers = capsule.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = false;
            }
        }

        private static Renderer[] ActiveSkins(Transform visual, out SkinnedMeshRenderer primary)
        {
            var skins = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var active = new List<Renderer>();
            primary = null;
            var best = 0f;
            for (var i = 0; i < skins.Length; i++)
            {
                var skin = skins[i];
                if (!skin.enabled || !skin.gameObject.activeInHierarchy)
                {
                    continue;
                }

                active.Add(skin);
                var size = skin.bounds.size.sqrMagnitude;
                if (size > best)
                {
                    best = size;
                    primary = skin;
                }
            }

            return active.ToArray();
        }

        private static void AssignRenderers(Object component, string propertyName, Renderer[] renderers)
        {
            if (component == null || renderers == null || renderers.Length == 0)
            {
                return;
            }

            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                return;
            }

            property.arraySize = renderers.Length;
            for (var i = 0; i < renderers.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Bounds RendererBounds(Transform visual)
        {
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            var has = false;
            var bounds = new Bounds(visual.position, Vector3.zero);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }

        private static float CapsuleHeight(GameObject root)
        {
            var motor = root.GetComponent<KinematicCharacterMotor>();
            if (motor == null)
            {
                return 0f;
            }

            var serialized = new SerializedObject(motor);
            var height = serialized.FindProperty("CapsuleHeight");
            return height != null ? height.floatValue : 0f;
        }

        private static void SetLayer(Transform transform, int layer)
        {
            transform.gameObject.layer = layer;
            for (var i = 0; i < transform.childCount; i++)
            {
                SetLayer(transform.GetChild(i), layer);
            }
        }

        private static SharedTuning ReadSharedTuning()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAnimatorBuilder.PlayerPrefabPath);
            var animator = player != null ? player.GetComponent<CharacterAnimator>() : null;
            if (animator == null)
            {
                return new SharedTuning
                {
                    RunReferenceSpeed = CharacterAnimationPose.RunReferenceSpeed,
                    DashClipLength = CharacterAnimationPose.DashDuration,
                };
            }

            var serialized = new SerializedObject(animator);
            return new SharedTuning
            {
                RunReferenceSpeed = serialized.FindProperty("runReferenceSpeed").floatValue,
                DashClipLength = serialized.FindProperty("dashClipLength").floatValue,
            };
        }

        private struct SharedTuning
        {
            public float RunReferenceSpeed;
            public float DashClipLength;
        }
    }
}
