using System.Collections.Generic;
using System.IO;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Players
{
    /// <summary>
    /// Builds the player Mecanim graph. Locomotion stays on the base layer. Swing and
    /// block stay on the masked upper body. The bow plays that same swing on a synced
    /// arms layer so the clip cannot yaw the spine off the play axis. Each clip state
    /// is a sub-state whose entry order is WeaponType: Knight, Swordsman, Hammer,
    /// 2 Handed, then Archer.
    /// </summary>
    public static class PlayerAnimatorBuilder
    {
        public const string ControllerPath = "Assets/Runtime/Content/Players/PlayerCharacter.controller";
        public const string MaskPath = "Assets/Runtime/Content/Players/PlayerUpperBody.mask";
        public const string BowArmsMaskPath = "Assets/Runtime/Content/Players/PlayerBowArms.mask";
        public const string PlayerPrefabPath = "Assets/Runtime/Content/Players/PlayerCharacter.prefab";
        public const string ClipSearchRoot = "Assets/ThirdParty";
        public const string KnightPack = "Knight Warrior Mecanim Animation Pack";

        private const float TransitionDuration = CharacterAnimationPose.PoseBlend;
        private const string ShortswordPrefabPath = "Assets/Runtime/Content/Weapons/Shortsword.prefab";
        private const string CleaverPrefabPath = "Assets/Runtime/Content/Weapons/Cleaver.prefab";
        private const string GreatswordPrefabPath = "Assets/Runtime/Content/Weapons/Greatsword.prefab";
        private const string BowPrefabPath = "Assets/Runtime/Content/Weapons/Bow.prefab";

        [MenuItem("Tools/Player/Build Mecanim Animator")]
        public static void Build()
        {
            var clips = ResolveClips();
            var weapons = ResolveStartingWeapons();
            StampStartingWeapons(weapons);
            var controller = BuildController(clips, ControllerPath, weapons);
            WirePrefab(controller, clips);
            CharacterPresentationBuilder.WireAll(controller);
            AssetDatabase.SaveAssets();
            Debug.Log(DescribeClips(clips));
        }

        public static PlayerAnimatorClipSet ResolveClips()
        {
            return FindClips(ClipSearchRoot);
        }

        public static PlayerAnimatorClipSet[] ResolveStartingWeapons()
        {
            return new[]
            {
                ResolvePack("Swordsman Warrior Mecanim Animation Pack", "Swordsman"),
                ResolvePack("Hammer Warrior Mecanim Animation Pack", "Hammer"),
                ResolvePack("2 Handed Warrior Mecanim Animation Pack", "2Handed"),
                ResolveArcher(),
            };
        }

        public static PlayerAnimatorClipSet ResolveArcher()
        {
            const string pack = "Archer Warrior Mecanim Animation Pack";
            var byName = FindNamedClips("Assets/ThirdParty/ExplosiveLLC/" + pack);
            return new PlayerAnimatorClipSet
            {
                Idle = PickRole(byName, new[] { "Idle1", "Idle" }, "Archer@Idle1.", pack),
                WalkSlow = PickRole(byName, new[] { "WalkSlow" }, "Archer@WalkSlow.", pack),
                Walk = PickRole(byName, new[] { "Walk" }, "Archer@Walk.", pack),
                Run = PickRole(byName, new[] { "Run_S", "Run" }, "Archer@Run.", pack),
                Jump = PickRole(byName, new[] { "Jump_S", "Jump" }, "Archer@Jump.", pack),
                Fall = PickRole(byName, new[] { "Fall" }, "Archer@Fall.", pack),
                Dash = PickRole(byName, new[] { "DashForward_S", "DashForward" }, "Archer@DashForward_S", pack),
                Backstep = PickRole(byName, new[] { "DashBackward" }, "Archer@DashBackward.FBX", pack),
                Attack = PickRole(byName, new[] { "RangeAttack1" }, "Archer@RangeAttack1.FBX", pack),
                MoveAttack = PickRole(byName, new[] { "RangeAttack1_Run" }, "Archer@RangeAttack1_Run.FBX", pack),
                Block = PickRole(byName, new[] { "Block" }, "Archer@Block.", pack),
                Death = PickRole(byName, new[] { "Death" }, "Archer@Death.", pack),
            };
        }

        public static void StampStartingWeapons(PlayerAnimatorClipSet[] weapons = null)
        {
            weapons ??= ResolveStartingWeapons();
            StampWeaponPrefab(ShortswordPrefabPath, CharacterAnimationParameters.SwordsmanWeapon, weapons[0]);
            StampWeaponPrefab(CleaverPrefabPath, CharacterAnimationParameters.HammerWeapon, weapons[1]);
            StampWeaponPrefab(GreatswordPrefabPath, CharacterAnimationParameters.TwoHandedWeapon, weapons[2]);
            StampWeaponPrefab(BowPrefabPath, CharacterAnimationParameters.ArcherWeapon, weapons[3]);
        }

        public static PlayerAnimatorClipSet ResolvePack(string packFolder, string filePrefix)
        {
            var root = "Assets/ThirdParty/ExplosiveLLC/" + packFolder;
            var byName = FindNamedClips(root);
            var set = new PlayerAnimatorClipSet
            {
                Idle = PickRole(byName, new[] { "Idle" }, filePrefix + "@Idle.", packFolder),
                WalkSlow = PickRole(byName, new[] { "WalkSlow" }, filePrefix + "@WalkSlow.", packFolder),
                Walk = PickRole(byName, new[] { "Walk" }, filePrefix + "@Walk.", packFolder),
                Run = PickRole(byName, new[] { "Run_S", "Run" }, filePrefix + "@Run.", packFolder),
                Jump = PickRole(byName, new[] { "Jump_S", "Jump" }, filePrefix + "@Jump.", packFolder),
                Fall = PickRole(byName, new[] { "Fall" }, filePrefix + "@Fall.", packFolder),
                Dash = PickRole(byName, new[] { "DashForward_S", "DashForward" }, filePrefix + "@DashForward_S", packFolder),
                Backstep = PickRole(byName, new[] { "DashBackward" }, filePrefix + "@DashBackward.FBX", packFolder),
                Attack = PickRole(byName, new[] { "Attack1" }, filePrefix + "@Attack1_S", packFolder),
                MoveAttack = PickRole(byName, new[] { "MoveAttack_S", "MoveAttack1" }, filePrefix + "@MoveAttack1_S", packFolder),
                Block = PickRole(byName, new[] { "Block" }, filePrefix + "@Block.", packFolder),
                Death = PickRole(byName, new[] { "Death" }, filePrefix + "@Death.", packFolder),
            };
            return set;
        }

        public static AnimatorController BuildController(
            PlayerAnimatorClipSet clips,
            string path,
            IReadOnlyList<PlayerAnimatorClipSet> weaponSets = null)
        {
            if (!clips.IsComplete)
            {
                clips = WithStandIns(clips);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (clips.UsedStandIn)
            {
                clips = PersistStandIns(controller, clips);
            }

            AddParameters(controller);
            var families = Families(clips, weaponSets);
            var baseMachine = controller.layers[0].stateMachine;
            ClearStates(baseMachine);
            var locomotion = AddVariantMachine(
                baseMachine,
                "Locomotion",
                new Vector3(280f, 80f, 0f),
                families,
                set => BuildGroundedTree(controller, set),
                (state, set) =>
                {
                    state.speed = 1f;
                    state.speedParameterActive = true;
                    state.speedParameter = CharacterAnimationParameters.LocomotionPlayback;
                });
            var air = AddVariantMachine(
                baseMachine,
                "Airborne",
                new Vector3(280f, 260f, 0f),
                families,
                set => BuildAirborneTree(controller, set),
                (state, set) =>
                {
                    state.speed = 1f;
                });
            var dash = AddVariantMachine(
                baseMachine,
                "Dash",
                new Vector3(560f, 20f, 0f),
                families,
                set => set.Dash,
                (state, set) =>
                {
                    state.speed = 1f;
                    state.speedParameterActive = true;
                    state.speedParameter = CharacterAnimationParameters.DashPlayback;
                    state.cycleOffset = 0f;
                });
            var backstep = AddVariantMachine(
                baseMachine,
                "Backstep",
                new Vector3(560f, 200f, 0f),
                families,
                set => set.Backstep != null ? set.Backstep : set.Dash,
                (state, set) =>
                {
                    state.speed = 0f;
                    state.cycleOffset = CharacterAnimationPose.BackstepHold;
                });
            AnimatorState turnLeft = null;
            AnimatorState turnRight = null;
            if (clips.TurnLeft != null && clips.TurnRight != null)
            {
                turnLeft = baseMachine.AddState("TurnLeft", new Vector3(560f, 380f, 0f));
                turnLeft.motion = clips.TurnLeft;
                turnLeft.writeDefaultValues = true;
                turnRight = baseMachine.AddState("TurnRight", new Vector3(560f, 460f, 0f));
                turnRight.motion = clips.TurnRight;
                turnRight.writeDefaultValues = true;
            }

            WireBaseTransitions(locomotion, air, dash, backstep);
            if (turnLeft != null && turnRight != null)
            {
                WireTurnTransitions(locomotion, air, dash, backstep, turnLeft, turnRight);
            }

            WireWeaponSelection(locomotion);
            WireWeaponSelection(air);
            WireWeaponSelection(dash);
            WireWeaponSelection(backstep);
            baseMachine.AddEntryTransition(locomotion);

            var upperMachine = CreateMachine(controller, CharacterAnimationParameters.UpperBodyLayer);
            BuildSwing(upperMachine, families);
            var deathMachine = CreateMachine(controller, CharacterAnimationParameters.DeathLayer);
            var death = AddVariantMachine(
                deathMachine,
                "Death",
                new Vector3(300f, 120f, 0f),
                families,
                set => set.Death,
                null);
            WireWeaponSelection(death);
            deathMachine.AddEntryTransition(death);

            var baseLayer = controller.layers[0];
            baseLayer.name = CharacterAnimationParameters.BaseLayer;
            baseLayer.defaultWeight = 1f;
            baseLayer.stateMachine = baseMachine;

            var layers = new AnimatorControllerLayer[4];
            layers[0] = baseLayer;
            layers[1] = new AnimatorControllerLayer
            {
                name = CharacterAnimationParameters.UpperBodyLayer,
                stateMachine = upperMachine,
                defaultWeight = 0f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                syncedLayerIndex = -1,
            };
            layers[2] = new AnimatorControllerLayer
            {
                name = CharacterAnimationParameters.DeathLayer,
                stateMachine = deathMachine,
                defaultWeight = 0f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                syncedLayerIndex = -1,
            };
            var bowMachine = new AnimatorStateMachine
            {
                name = CharacterAnimationParameters.BowArmsLayer,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(bowMachine, controller);
            layers[3] = new AnimatorControllerLayer
            {
                name = CharacterAnimationParameters.BowArmsLayer,
                stateMachine = bowMachine,
                defaultWeight = 0f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                syncedLayerIndex = 1,
            };
            controller.layers = layers;
            AssignMask(controller, BuildUpperBodyMask());
            AssignBowArmsMask(controller, BuildBowArmsMask());

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        public static AvatarMask BuildUpperBodyMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, MaskPath);
            }

            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                mask.SetHumanoidBodyPartActive(part, false);
            }

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        public static AvatarMask BuildBowArmsMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(BowArmsMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, BowArmsMaskPath);
            }

            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                mask.SetHumanoidBodyPartActive(part, false);
            }

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        public static void WirePrefab(AnimatorController controller, PlayerAnimatorClipSet clips)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var gfx = root.transform.Find("GFX");
                var visual = root.transform.Find("Visual");
                if (visual == null)
                {
                    var visualObject = new GameObject("Visual");
                    visual = visualObject.transform;
                    visual.SetParent(root.transform, false);
                }

                visual.localPosition = Vector3.zero;
                visual.localEulerAngles = new Vector3(0f, CharacterAnimationPose.VisualYaw(1), 0f);
                visual.localScale = Vector3.one;

                var unityAnimator = FindCharacterAnimator(root.transform);
                if (unityAnimator != null && unityAnimator.transform != root.transform && unityAnimator.transform != visual)
                {
                    var character = unityAnimator.transform;
                    character.SetParent(visual, false);
                    character.localPosition = Vector3.zero;
                    character.localEulerAngles = Vector3.zero;
                    character.localScale = Vector3.one;
                }

                if (unityAnimator == null)
                {
                    unityAnimator = root.GetComponent<Animator>();
                    if (unityAnimator == null)
                    {
                        unityAnimator = root.gameObject.AddComponent<Animator>();
                    }
                }

                DisableRootMotion(unityAnimator);
                unityAnimator.runtimeAnimatorController = controller;
                unityAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (unityAnimator.avatar == null)
                {
                    unityAnimator.avatar = clips.Avatar;
                }

                var capsuleRenderer = gfx != null ? gfx.GetComponentInChildren<MeshRenderer>(true) : null;
                var skinned = visual.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (capsuleRenderer != null && skinned != null)
                {
                    capsuleRenderer.enabled = false;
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
                serialized.FindProperty("dash").objectReferenceValue = root.GetComponent<DashModule>();
                serialized.FindProperty("backstep").objectReferenceValue = root.GetComponent<BackstepModule>();
                serialized.FindProperty("weapon").objectReferenceValue = root.GetComponent<WeaponModule>();
                serialized.FindProperty("block").objectReferenceValue = root.GetComponent<BlockModule>();
                serialized.FindProperty("defeat").objectReferenceValue = root.GetComponent<PlayerDefeatSequence>();
                serialized.FindProperty("visualRoot").objectReferenceValue = visual;
                serialized.FindProperty("capsuleRenderer").objectReferenceValue = capsuleRenderer;
                serialized.FindProperty("dashClipLength").floatValue = clips.Dash != null ? clips.Dash.length : CharacterAnimationPose.DashDuration;
                var dashModule = root.GetComponent<DashModule>();
                if (dashModule != null)
                {
                    var dashObject = new SerializedObject(dashModule);
                    dashObject.FindProperty("travel").animationCurveValue = DashTravelSampler.Sample(clips.DashTravel);
                    dashObject.ApplyModifiedPropertiesWithoutUndo();
                }
                serialized.FindProperty("runReferenceSpeed").floatValue = RunThreshold(clips);
                serialized.FindProperty("swingStrikeTime").floatValue = StrikeTime(clips.Attack);
                serialized.FindProperty("swingWindowSeconds").floatValue = CharacterAnimationPose.ActiveDuration;
                CharacterPresentationBuilder.AssignFootsteps(serialized);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static float AuthoredHorizontalSpeed(AnimationClip clip)
        {
            if (clip == null)
            {
                return 0f;
            }

            var speed = clip.averageSpeed;
            return Mathf.Max(Mathf.Abs(speed.x), Mathf.Abs(speed.z));
        }

        private static string DescribeClips(PlayerAnimatorClipSet clips)
        {
            if (clips.UsedStandIn)
            {
                return "[PlayerAnimator] Built with stand-in clips. Re-run Tools/Player/Build Mecanim Animator after the Knight clips are under Assets/ThirdParty.";
            }

            return "[PlayerAnimator] Built from imported clips. "
                + ClipNote("Idle", clips.Idle)
                + ClipNote("WalkSlow", clips.WalkSlow)
                + ClipNote("Walk", clips.Walk)
                + ClipNote("Run", clips.Run)
                + ClipNote("Jump", clips.Jump)
                + ClipNote("Fall", clips.Fall)
                + ClipNote("Dash", clips.Dash)
                + ClipNote("Backstep", clips.Backstep)
                + ClipNote("Attack", clips.Attack)
                + ClipNote("MoveAttack", clips.MoveAttack)
                + ClipNote("Block", clips.Block)
                + ClipNote("Death", clips.Death)
                + " authoredRunSpeed=" + AuthoredHorizontalSpeed(clips.Run).ToString("0.###");
        }

        private static string ClipNote(string label, AnimationClip clip)
        {
            if (clip == null)
            {
                return label + "=missing";
            }

            return label + "=" + clip.name + "@" + clip.length.ToString("0.###") + "s ";
        }

        private static Animator FindCharacterAnimator(Transform root)
        {
            var animators = root.GetComponentsInChildren<Animator>(true);
            for (var i = 0; i < animators.Length; i++)
            {
                if (animators[i].gameObject != root.gameObject)
                {
                    return animators[i];
                }
            }

            return null;
        }

        private static void AssignMask(AnimatorController controller, AvatarMask mask)
        {
            var layers = controller.layers;
            for (var i = 0; i < layers.Length; i++)
            {
                if (layers[i].name != CharacterAnimationParameters.UpperBodyLayer)
                {
                    continue;
                }

                layers[i].avatarMask = mask;
            }

            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        private static void AssignBowArmsMask(AnimatorController controller, AvatarMask mask)
        {
            var layers = controller.layers;
            for (var i = 0; i < layers.Length; i++)
            {
                if (layers[i].name != CharacterAnimationParameters.BowArmsLayer)
                {
                    continue;
                }

                layers[i].avatarMask = mask;
                layers[i].syncedLayerIndex = 1;
                layers[i].defaultWeight = 0f;
                layers[i].blendingMode = AnimatorLayerBlendingMode.Override;
            }

            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        private static BlendTree BuildGroundedTree(AnimatorController controller, PlayerAnimatorClipSet clips)
        {
            var grounded = CreateTree(controller, "Grounded", BlendTreeType.Simple1D, CharacterAnimationParameters.Speed);
            Set1D(grounded, GroundedMotions(clips));
            return grounded;
        }

        private static BlendTree BuildAirborneTree(AnimatorController controller, PlayerAnimatorClipSet clips)
        {
            var airborne = CreateTree(controller, "Airborne", BlendTreeType.Simple1D, CharacterAnimationParameters.VerticalSpeed);
            Set1D(
                airborne,
                (clips.Fall, CharacterAnimationPose.FallSpeed),
                (clips.Fall, CharacterAnimationPose.FallPoseSpeed),
                (clips.Jump, CharacterAnimationPose.JumpPoseSpeed),
                (clips.Jump, CharacterAnimationPose.JumpSpeed));
            return airborne;
        }

        private static void WireBaseTransitions(
            AnimatorStateMachine locomotion,
            AnimatorStateMachine air,
            AnimatorStateMachine dash,
            AnimatorStateMachine backstep)
        {
            AddTransition(locomotion, dash, CharacterAnimationPose.DashRootEnterBlend, (AnimatorConditionMode.If, CharacterAnimationParameters.IsDashing));
            AddTransition(air, dash, CharacterAnimationPose.DashRootEnterBlend, (AnimatorConditionMode.If, CharacterAnimationParameters.IsDashing));
            AddTransition(backstep, dash, CharacterAnimationPose.DashRootEnterBlend, (AnimatorConditionMode.If, CharacterAnimationParameters.IsDashing));

            AddTransition(
                locomotion,
                backstep,
                CharacterAnimationPose.DashEnterBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsBackstepping),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));
            AddTransition(
                air,
                backstep,
                CharacterAnimationPose.DashEnterBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsBackstepping),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));
            AddTransition(
                dash,
                backstep,
                CharacterAnimationPose.DashEnterBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsBackstepping),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));

            AddTransition(
                dash,
                air,
                CharacterAnimationPose.DashExitBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping));
            AddTransition(
                dash,
                locomotion,
                CharacterAnimationPose.LandBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing),
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping));

            AddTransition(
                backstep,
                air,
                CharacterAnimationPose.DashExitBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));
            AddTransition(
                backstep,
                locomotion,
                CharacterAnimationPose.LandBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping),
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));

            AddTransition(
                locomotion,
                air,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping));
            AddTransition(
                air,
                locomotion,
                CharacterAnimationPose.LandBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsGrounded),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping));
        }

        private static (Motion motion, float threshold)[] GroundedMotions(PlayerAnimatorClipSet clips)
        {
            var motions = new List<(Motion motion, float threshold)>
            {
                (clips.Idle, 0f),
                (clips.Idle, CharacterAnimationPose.SpeedDeadzone),
            };

            var previous = CharacterAnimationPose.SpeedDeadzone;
            if (clips.WalkSlow != null)
            {
                var walkSlow = GaitSpeed(clips.WalkSlow, previous, CharacterAnimationPose.WalkSlowFallbackSpeed);
                motions.Add((clips.WalkSlow, walkSlow));
                previous = walkSlow;
            }

            if (clips.Walk != null)
            {
                var walk = GaitSpeed(clips.Walk, previous, CharacterAnimationPose.WalkFallbackSpeed);
                motions.Add((clips.Walk, walk));
                previous = walk;
            }

            motions.Add((clips.Run, GaitSpeed(clips.Run, previous, CharacterAnimationPose.RunReferenceSpeed)));
            return motions.ToArray();
        }

        private static float RunThreshold(PlayerAnimatorClipSet clips)
        {
            var motions = GroundedMotions(clips);
            return motions[motions.Length - 1].threshold;
        }

        private static float GaitSpeed(AnimationClip clip, float previous, float fallback)
        {
            var authored = AuthoredHorizontalSpeed(clip);
            if (authored >= CharacterAnimationPose.MinimumAuthoredSpeed && authored > previous)
            {
                return authored;
            }

            return Mathf.Max(fallback, previous + CharacterAnimationPose.SpeedDeadzone);
        }

        public static void DisableRootMotion(Animator unityAnimator)
        {
            if (unityAnimator == null)
            {
                return;
            }

            unityAnimator.applyRootMotion = false;
        }

        public static void BakeDashTravel()
        {
            var clips = ResolveClips();
            var curve = DashTravelSampler.Sample(clips.DashTravel);
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var dash = root.GetComponent<DashModule>();
                var dashObject = new SerializedObject(dash);
                dashObject.FindProperty("travel").animationCurveValue = curve;
                dashObject.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Dash travel curve end {DashRootMotion.CurveEnd(curve)} keys {curve.length}.");
        }

        private static void BuildSwing(
            AnimatorStateMachine machine,
            IReadOnlyList<PlayerAnimatorClipSet> families)
        {
            var empty = machine.AddState("Empty", new Vector3(280f, 40f, 0f));
            var swing = AddVariantMachine(
                machine,
                CharacterAnimationParameters.SwingState,
                new Vector3(280f, 220f, 0f),
                families,
                set => set.Attack,
                (state, set) =>
                {
                    state.speed = 1f;
                    state.speedParameterActive = true;
                    state.speedParameter = CharacterAnimationParameters.SwingPlayback;
                });
            var block = AddVariantMachine(
                machine,
                "Block",
                new Vector3(560f, 130f, 0f),
                families,
                set => set.Block,
                null);
            machine.defaultState = empty;

            AddTransition(empty, swing, AnimatorConditionMode.If, CharacterAnimationParameters.IsSwinging);
            AddTransition(
                empty,
                block,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsBlocking),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsSwinging));
            AddTransition(block, swing, AnimatorConditionMode.If, CharacterAnimationParameters.IsSwinging);
            AddTransition(block, empty, AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBlocking);
            AddTransition(
                swing,
                block,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsSwinging),
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsBlocking));
            AddTransition(
                swing,
                empty,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsSwinging),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBlocking));
            WireWeaponSelection(swing);
            WireWeaponSelection(block);
        }

        public static float ClipStrikeTime(AnimationClip clip)
        {
            return StrikeTime(clip);
        }

        public static AnimationClip FindImportedClip(string pathFragment)
        {
            var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { ClipSearchRoot });
            AnimationClip best = null;
            var bestScore = int.MinValue;
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.IndexOf(pathFragment, System.StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (var a = 0; a < assets.Length; a++)
                {
                    if (assets[a] is not AnimationClip clip || clip.name.StartsWith("__preview__"))
                    {
                        continue;
                    }

                    var score = RoleScore(path, pathFragment);
                    if (score > bestScore)
                    {
                        best = clip;
                        bestScore = score;
                    }
                }
            }

            return best;
        }

        public static AnimatorOverrideController CreateOverride(
            AnimatorController source,
            string path,
            AnimationClip attack)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            var over = new AnimatorOverrideController(source);
            AssetDatabase.CreateAsset(over, path);
            var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            over.GetOverrides(pairs);
            var originalAttack = FindMotion(source, CharacterAnimationParameters.SwingState);
            for (var i = 0; i < pairs.Count; i++)
            {
                var replacement = pairs[i].Value;
                if (attack != null && pairs[i].Key == originalAttack)
                {
                    replacement = attack;
                }

                pairs[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, replacement);
            }

            over.ApplyOverrides(pairs);
            EditorUtility.SetDirty(over);
            return over;
        }

        private static Motion FindMotion(AnimatorController controller, string stateName)
        {
            var layers = controller.layers;
            for (var layer = 0; layer < layers.Length; layer++)
            {
                var motion = FindMotion(layers[layer].stateMachine, stateName);
                if (motion != null)
                {
                    return motion;
                }
            }

            return null;
        }

        private static Motion FindMotion(AnimatorStateMachine machine, string stateName)
        {
            if (machine == null)
            {
                return null;
            }

            var states = machine.states;
            for (var i = 0; i < states.Length; i++)
            {
                if (states[i].state.name == stateName)
                {
                    return states[i].state.motion;
                }
            }

            var machines = machine.stateMachines;
            for (var i = 0; i < machines.Length; i++)
            {
                var child = machines[i].stateMachine;
                if (child.name == stateName)
                {
                    var knight = FindState(child, CharacterAnimationParameters.WeaponStateName(CharacterAnimationParameters.KnightWeapon));
                    if (knight != null)
                    {
                        return knight.motion;
                    }
                }

                var nested = FindMotion(child, stateName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static float StrikeTime(AnimationClip clip)
        {
            if (clip == null || clip.length <= 0f)
            {
                return CharacterAnimationPose.ActiveDuration;
            }

            var events = AnimationUtility.GetAnimationEvents(clip);
            for (var i = 0; i < events.Length; i++)
            {
                var name = events[i].functionName ?? string.Empty;
                if (name.IndexOf("shoot", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("hit", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("impact", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("attack", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return Mathf.Clamp(events[i].time, 0.0001f, clip.length);
                }
            }

            return Mathf.Clamp(clip.length * 0.3f, 0.0001f, clip.length);
        }

        private static void WireTurnTransitions(
            AnimatorStateMachine locomotion,
            AnimatorStateMachine air,
            AnimatorStateMachine dash,
            AnimatorStateMachine backstep,
            AnimatorState turnLeft,
            AnimatorState turnRight)
        {
            AddTransition(
                locomotion,
                turnLeft,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.TurnLeft));
            AddTransition(
                locomotion,
                turnRight,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.TurnLeft));
            AddTransition(
                air,
                turnLeft,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.TurnLeft));
            AddTransition(
                air,
                turnRight,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.TurnLeft));
            AddTransition(
                turnLeft,
                locomotion,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsGrounded));
            AddTransition(
                turnLeft,
                air,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsGrounded));
            AddTransition(
                turnRight,
                locomotion,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsGrounded));
            AddTransition(
                turnRight,
                air,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsGrounded));
            AddTransition(
                dash,
                turnLeft,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.TurnLeft),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsDashing));
            AddTransition(
                backstep,
                turnLeft,
                CharacterAnimationPose.PoseBlend,
                (AnimatorConditionMode.If, CharacterAnimationParameters.IsTurning),
                (AnimatorConditionMode.If, CharacterAnimationParameters.TurnLeft),
                (AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsBackstepping));
        }

        private static void AddParameters(AnimatorController controller)
        {
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.Speed, 0f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.VerticalSpeed, 0f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.GroundedWeight, 1f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.AirborneWeight, 0f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.DashWeight, 0f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.LocomotionWeight, 1f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.LocomotionPlayback, 1f));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.DashPlayback, 1f));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsSwinging));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsDashing));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsBackstepping));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsGrounded));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsBlocking));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.Dead));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.IsTurning));
            controller.AddParameter(BoolParameter(CharacterAnimationParameters.TurnLeft));
            controller.AddParameter(FloatParameter(CharacterAnimationParameters.SwingPlayback, 1f));
            controller.AddParameter(IntParameter(CharacterAnimationParameters.WeaponType, CharacterAnimationParameters.KnightWeapon));
        }

        private static AnimatorControllerParameter FloatParameter(string name, float value)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = value,
            };
        }

        private static AnimatorControllerParameter BoolParameter(string name)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = false,
            };
        }

        private static AnimatorControllerParameter IntParameter(string name, int value)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Int,
                defaultInt = value,
            };
        }

        private static AnimatorStateMachine CreateMachine(AnimatorController controller, string name)
        {
            var machine = new AnimatorStateMachine
            {
                name = name,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(machine, controller);
            return machine;
        }

        private static BlendTree CreateTree(AnimatorController controller, string name, BlendTreeType type, string parameter)
        {
            var tree = new BlendTree
            {
                name = name,
                blendType = type,
                blendParameter = parameter,
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        private static void Set1D(BlendTree tree, params (Motion motion, float threshold)[] children)
        {
            var motions = new ChildMotion[children.Length];
            for (var i = 0; i < children.Length; i++)
            {
                motions[i] = new ChildMotion
                {
                    motion = children[i].motion,
                    threshold = children[i].threshold,
                    timeScale = 1f,
                };
            }

            tree.useAutomaticThresholds = false;
            tree.children = motions;
            EditorUtility.SetDirty(tree);
        }

        private static void AddTransition(AnimatorState source, AnimatorStateMachine destination, AnimatorConditionMode mode, string parameter)
        {
            AddTransition(source, destination, TransitionDuration, (mode, parameter));
        }

        private static void AddTransition(
            AnimatorState source,
            AnimatorStateMachine destination,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            AddTransition(source, destination, TransitionDuration, conditions);
        }

        private static void AddTransition(AnimatorStateMachine source, AnimatorStateMachine destination, AnimatorConditionMode mode, string parameter)
        {
            AddTransition(source, destination, TransitionDuration, (mode, parameter));
        }

        private static void AddTransition(
            AnimatorStateMachine source,
            AnimatorStateMachine destination,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            AddTransition(source, destination, TransitionDuration, conditions);
        }

        private static void AddTransition(AnimatorStateMachine source, AnimatorState destination, AnimatorConditionMode mode, string parameter)
        {
            AddTransition(source, destination, TransitionDuration, (mode, parameter));
        }

        private static void AddTransition(
            AnimatorStateMachine source,
            AnimatorState destination,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            AddTransition(source, destination, TransitionDuration, conditions);
        }

        private static void AddTransition(
            AnimatorStateMachine source,
            AnimatorStateMachine destination,
            float duration,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            var states = source.states;
            for (var i = 0; i < states.Length; i++)
            {
                AddTransition(states[i].state, destination, duration, conditions);
            }
        }

        private static void AddTransition(
            AnimatorStateMachine source,
            AnimatorState destination,
            float duration,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            var states = source.states;
            for (var i = 0; i < states.Length; i++)
            {
                AddTransition(states[i].state, destination, duration, conditions);
            }
        }

        private static void AddTransition(
            AnimatorState source,
            AnimatorStateMachine destination,
            float duration,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            var transition = source.AddTransition(destination);
            ArmTransition(transition, duration, conditions);
        }

        private static void AddTransition(
            AnimatorState source,
            AnimatorState destination,
            float duration,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            var transition = source.AddTransition(destination);
            ArmTransition(transition, duration, conditions);
        }

        private static void ArmTransition(
            AnimatorStateTransition transition,
            float duration,
            (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            transition.hasExitTime = false;
            transition.exitTime = 0f;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.interruptionSource = TransitionInterruptionSource.Destination;
            transition.orderedInterruption = true;
            for (var i = 0; i < conditions.Length; i++)
            {
                transition.AddCondition(conditions[i].mode, 0f, conditions[i].parameter);
            }
        }

        private static IReadOnlyList<PlayerAnimatorClipSet> Families(
            PlayerAnimatorClipSet knight,
            IReadOnlyList<PlayerAnimatorClipSet> weaponSets)
        {
            var families = new List<PlayerAnimatorClipSet> { knight, null, null, null, null };
            if (weaponSets == null)
            {
                return families;
            }

            for (var i = 0; i < weaponSets.Count && i < 4; i++)
            {
                var set = weaponSets[i];
                families[i + 1] = set != null && set.IsComplete ? set : null;
            }

            return families;
        }

        private static AnimatorStateMachine AddVariantMachine(
            AnimatorStateMachine parent,
            string name,
            Vector3 position,
            IReadOnlyList<PlayerAnimatorClipSet> families,
            System.Func<PlayerAnimatorClipSet, Motion> motion,
            System.Action<AnimatorState, PlayerAnimatorClipSet> configure)
        {
            var machine = parent.AddStateMachine(name, position);
            var select = machine.AddState(CharacterAnimationParameters.SelectState, new Vector3(40f, 0f, 0f));
            select.writeDefaultValues = false;
            machine.defaultState = select;
            for (var type = 0; type < families.Count; type++)
            {
                var set = families[type];
                if (set == null)
                {
                    continue;
                }

                var clip = motion(set);
                if (clip == null)
                {
                    continue;
                }

                var state = machine.AddState(
                    CharacterAnimationParameters.WeaponStateName(type),
                    new Vector3(280f, 70f * type, 0f));
                state.motion = clip;
                configure?.Invoke(state, set);
            }

            return machine;
        }

        private static void WireWeaponSelection(AnimatorStateMachine machine)
        {
            var select = FindState(machine, CharacterAnimationParameters.SelectState);
            if (select == null)
            {
                return;
            }

            for (var type = CharacterAnimationParameters.KnightWeapon; type <= CharacterAnimationParameters.ArcherWeapon; type++)
            {
                var child = FindState(machine, CharacterAnimationParameters.WeaponStateName(type));
                if (child == null)
                {
                    continue;
                }

                var enter = select.AddTransition(child);
                ArmTransition(enter, TransitionDuration, System.Array.Empty<(AnimatorConditionMode, string)>());
                enter.AddCondition(AnimatorConditionMode.Equals, type, CharacterAnimationParameters.WeaponType);

                var leave = child.AddTransition(select);
                ArmTransition(leave, TransitionDuration, System.Array.Empty<(AnimatorConditionMode, string)>());
                leave.AddCondition(AnimatorConditionMode.NotEqual, type, CharacterAnimationParameters.WeaponType);
            }
        }

        private static AnimatorState FindState(AnimatorStateMachine machine, string name)
        {
            var states = machine.states;
            for (var i = 0; i < states.Length; i++)
            {
                if (states[i].state.name == name)
                {
                    return states[i].state;
                }
            }

            return null;
        }

        public static void StampWeaponPrefab(string prefabPath, int weaponType, PlayerAnimatorClipSet clips)
        {
            if (clips == null || !clips.IsComplete || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning("[PlayerAnimator] Skipped weapon animation stamp for " + prefabPath);
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var set = root.GetComponent<WeaponAnimationSet>() ?? root.AddComponent<WeaponAnimationSet>();
                var serialized = new SerializedObject(set);
                serialized.FindProperty("weaponType").intValue = weaponType;
                serialized.FindProperty("idle").objectReferenceValue = clips.Idle;
                serialized.FindProperty("walkSlow").objectReferenceValue = clips.WalkSlow;
                serialized.FindProperty("walk").objectReferenceValue = clips.Walk;
                serialized.FindProperty("run").objectReferenceValue = clips.Run;
                serialized.FindProperty("jump").objectReferenceValue = clips.Jump;
                serialized.FindProperty("fall").objectReferenceValue = clips.Fall;
                serialized.FindProperty("dash").objectReferenceValue = clips.Dash;
                serialized.FindProperty("backstep").objectReferenceValue = clips.Backstep;
                serialized.FindProperty("attack").objectReferenceValue = clips.Attack;
                serialized.FindProperty("moveAttack").objectReferenceValue = clips.MoveAttack != null ? clips.MoveAttack : clips.Attack;
                serialized.FindProperty("block").objectReferenceValue = clips.Block;
                serialized.FindProperty("death").objectReferenceValue = clips.Death;
                serialized.FindProperty("swingStrikeTime").floatValue = ClipStrikeTime(clips.Attack);
                serialized.FindProperty("moveSwingStrikeTime").floatValue = ClipStrikeTime(
                    clips.MoveAttack != null ? clips.MoveAttack : clips.Attack);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ClearStates(AnimatorStateMachine machine)
        {
            var states = machine.states;
            for (var i = states.Length - 1; i >= 0; i--)
            {
                machine.RemoveState(states[i].state);
            }
        }

        private static PlayerAnimatorClipSet FindClips(string root)
        {
            var set = new PlayerAnimatorClipSet();
            var byName = FindNamedClips(root);
            set.Idle = PickRole(byName, new[] { "Idle" }, "Knight@Idle.", KnightPack);
            set.WalkSlow = PickRole(byName, new[] { "WalkSlow" }, "Knight@WalkSlow.", KnightPack);
            set.Walk = PickRole(byName, new[] { "Walk" }, "Knight@Walk.", KnightPack);
            set.Run = PickRole(byName, new[] { "Run_S", "Run" }, "Knight@Run.", KnightPack);
            set.Jump = PickRole(byName, new[] { "Jump_S", "Jump" }, "Knight@Jump.", KnightPack);
            set.Fall = PickRole(byName, new[] { "Fall" }, "Knight@Fall.", KnightPack);
            set.Dash = PickRole(byName, new[] { "DashForward_S", "DashForward" }, "DashForward_S", KnightPack);
            set.DashTravel = PickRole(byName, new[] { "DashForward" }, "Knight@DashForward.FBX", KnightPack);
            set.Backstep = PickRole(byName, new[] { "DashBackward" }, "Knight@DashBackward.FBX", KnightPack);
            set.Attack = PickRole(byName, new[] { "Attack1" }, "Attack1_S", KnightPack);
            set.MoveAttack = PickRole(byName, new[] { "MoveAttack_S", "MoveAttack1" }, "MoveAttack1_S", KnightPack);
            set.Block = PickRole(byName, new[] { "Block" }, "Knight@Block.", KnightPack);
            set.Death = PickRole(byName, new[] { "Death" }, "Knight@Death.", KnightPack);
            set.TurnLeft = FindImportedClip("Armed-Turn-Left-180");
            set.TurnRight = FindImportedClip("Armed-Turn-Right-180");
            set.Avatar = FindHumanoidAvatar(root);
            return set;
        }

        private static Dictionary<string, List<AnimationClip>> FindNamedClips(string root)
        {
            var byName = new Dictionary<string, List<AnimationClip>>();
            if (!AssetDatabase.IsValidFolder(root))
            {
                return byName;
            }

            var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { root });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith("PlayerCharacter.controller"))
                {
                    continue;
                }

                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (var a = 0; a < assets.Length; a++)
                {
                    if (assets[a] is not AnimationClip clip || clip.name.StartsWith("__preview__"))
                    {
                        continue;
                    }

                    if (!byName.TryGetValue(clip.name, out var list))
                    {
                        list = new List<AnimationClip>();
                        byName.Add(clip.name, list);
                    }

                    list.Add(clip);
                }
            }

            return byName;
        }

        private static AnimationClip PickRole(
            Dictionary<string, List<AnimationClip>> byName,
            string[] names,
            string preferredPath,
            string requiredFolder = null)
        {
            var candidates = new List<AnimationClip>();
            for (var i = 0; i < names.Length; i++)
            {
                if (byName.TryGetValue(names[i], out var list))
                {
                    candidates.AddRange(list);
                }
            }

            if (!string.IsNullOrEmpty(requiredFolder))
            {
                candidates.RemoveAll(clip => AssetDatabase.GetAssetPath(clip).IndexOf(requiredFolder, System.StringComparison.Ordinal) < 0);
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            candidates.Sort((a, b) =>
                RoleScore(AssetDatabase.GetAssetPath(b), preferredPath)
                    .CompareTo(RoleScore(AssetDatabase.GetAssetPath(a), preferredPath)));
            return candidates[0];
        }

        private static int RoleScore(string path, string preferredPath)
        {
            var score = Score(path);
            if (!string.IsNullOrEmpty(preferredPath) && path.Contains(preferredPath))
            {
                score += 20;
            }

            if (path.Contains("_S."))
            {
                score += 8;
            }

            if (path.Contains("Parry")
                || path.Contains("Sheathed")
                || path.Contains("HitReact")
                || path.Contains("BlockBreak")
                || path.Contains("Jump-Attack"))
            {
                score -= 50;
            }

            return score;
        }

        private static int Score(string path)
        {
            var score = 0;
            if (path.Contains("ThirdParty"))
            {
                score += 4;
            }

            if (path.Contains("Swordsman") || path.Contains("Warrior"))
            {
                score += 2;
            }

            return score;
        }

        private static Avatar FindHumanoidAvatar(string root)
        {
            var guids = AssetDatabase.FindAssets("t:Avatar", new[] { root });
            Avatar fallback = null;
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (var a = 0; a < assets.Length; a++)
                {
                    if (assets[a] is not Avatar avatar || !avatar.isHuman)
                    {
                        continue;
                    }

                    fallback ??= avatar;
                    if (path.Contains(KnightPack))
                    {
                        return avatar;
                    }
                }
            }

            return fallback;
        }

        private static PlayerAnimatorClipSet WithStandIns(PlayerAnimatorClipSet clips)
        {
            clips.UsedStandIn = true;
            return clips;
        }

        private static PlayerAnimatorClipSet PersistStandIns(AnimatorController controller, PlayerAnimatorClipSet clips)
        {
            clips.Idle ??= StandIn(controller, "Idle", 1.5f, true);
            clips.Run ??= StandIn(controller, "Run_S", 0.8f, true);
            clips.Jump ??= StandIn(controller, "Jump_S", 0.4f, false);
            clips.Fall ??= StandIn(controller, "Fall", 0.6f, true);
            clips.Dash ??= StandIn(controller, "DashForward_S", 0.4f, false);
            clips.Backstep ??= StandIn(controller, "DashBackward", 0.4f, false);
            clips.Attack ??= StandIn(controller, "Attack1", 0.5f, false);
            clips.MoveAttack ??= StandIn(controller, "MoveAttack_S", 0.5f, false);
            clips.Block ??= StandIn(controller, "Block", 1f, true);
            clips.Death ??= StandIn(controller, "Death", 1.2f, false);
            clips.UsedStandIn = true;
            return clips;
        }

        private static AnimationClip StandIn(AnimatorController controller, string name, float length, bool loop)
        {
            var clip = new AnimationClip
            {
                name = name,
                frameRate = 30f,
            };
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, length, 0.01f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.AddObjectToAsset(clip, controller);
            return clip;
        }
    }

    public sealed class PlayerAnimatorClipSet
    {
        public AnimationClip Idle;
        public AnimationClip WalkSlow;
        public AnimationClip Walk;
        public AnimationClip Run;
        public AnimationClip Jump;
        public AnimationClip Fall;
        public AnimationClip Dash;
        public AnimationClip DashTravel;
        public AnimationClip Backstep;
        public AnimationClip Attack;
        public AnimationClip MoveAttack;
        public AnimationClip Block;
        public AnimationClip Death;
        public AnimationClip TurnLeft;
        public AnimationClip TurnRight;
        public Avatar Avatar;
        public bool UsedStandIn;

        public bool IsComplete =>
            this.Idle != null
            && this.Run != null
            && this.Jump != null
            && this.Fall != null
            && this.Dash != null
            && this.Backstep != null
            && this.Attack != null
            && this.Block != null
            && this.Death != null;
    }
}
