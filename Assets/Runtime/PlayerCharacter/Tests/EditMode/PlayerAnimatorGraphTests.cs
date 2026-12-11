using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class PlayerAnimatorGraphTests
    {
        private const string TempDirectory = "Assets/Runtime/PlayerCharacter/Tests/EditMode/TempAnimator";
        private string controllerPath;

        [SetUp]
        public void SetUp()
        {
            this.controllerPath = TempDirectory + "/TempPlayer.controller";
            if (AssetDatabase.IsValidFolder(TempDirectory))
            {
                AssetDatabase.DeleteAsset(TempDirectory);
            }

            AssetDatabase.CreateFolder("Assets/Runtime/PlayerCharacter/Tests/EditMode", "TempAnimator");
        }

        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.IsValidFolder(TempDirectory))
            {
                AssetDatabase.DeleteAsset(TempDirectory);
            }
        }

        [Test]
        public void BuildController_UsesDirectBlendsBoolsAndADeathLayer()
        {
            var attack = Clip("Attack1", 1f, strikeAt: 0.4f);
            var set = new PlayerAnimatorClipSet
            {
                Idle = Clip("Idle", 1f, loop: true),
                Run = Clip("Run_S", 0.8f, loop: true),
                Jump = Clip("Jump_S", 0.4f, loop: false),
                Fall = Clip("Fall", 0.6f, loop: true),
                Dash = Clip("DashForward_S", 0.36f, loop: false),
                Backstep = Clip("DashBackward_S", 0.36f, loop: false),
                Attack = attack,
                MoveAttack = Clip("MoveAttack_S", 0.8f, loop: false),
                Block = Clip("Block", 1f, loop: true),
                Death = Clip("Death", 1.2f, loop: false),
            };

            var controller = PlayerAnimatorBuilder.BuildController(set, this.controllerPath);

            Assert.That(controller.parameters.Any(parameter => parameter.type == AnimatorControllerParameterType.Trigger), Is.False);
            Assert.That(controller.layers, Has.Length.EqualTo(3));
            Assert.That(controller.layers[0].name, Is.EqualTo(CharacterAnimationParameters.BaseLayer));
            Assert.That(controller.layers[1].name, Is.EqualTo(CharacterAnimationParameters.UpperBodyLayer));
            Assert.That(controller.layers[1].defaultWeight, Is.EqualTo(0f));
            Assert.That(controller.layers[2].name, Is.EqualTo(CharacterAnimationParameters.DeathLayer));
            Assert.That(controller.layers[2].defaultWeight, Is.EqualTo(0f));
            Assert.That(controller.layers[0].stateMachine.anyStateTransitions, Is.Empty);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "IsMoveSwinging"), Is.False);
            var machine = controller.layers[0].stateMachine;
            Assert.That(machine.states, Has.Length.EqualTo(4));
            Assert.That(
                machine.states.Select(child => child.state.name),
                Is.EquivalentTo(new[] { "Locomotion", "Airborne", "Dash", "Backstep" }));

            var locomotion = State(machine, "Locomotion");
            var air = State(machine, "Airborne");
            var dash = State(machine, "Dash");
            Assert.That(machine.defaultState, Is.SameAs(locomotion));
            Assert.That(locomotion.speedParameter, Is.EqualTo(CharacterAnimationParameters.LocomotionPlayback));
            var grounded = (BlendTree)locomotion.motion;
            Assert.That(grounded.children.Select(child => child.threshold), Is.EqualTo(new[] { 0f, CharacterAnimationPose.SpeedDeadzone, CharacterAnimationPose.RunReferenceSpeed }));
            Assert.That(grounded.children[0].motion, Is.SameAs(grounded.children[1].motion));

            var airborne = (BlendTree)air.motion;
            Assert.That(
                airborne.children.Select(child => child.threshold),
                Is.EqualTo(new[]
                {
                    CharacterAnimationPose.FallSpeed,
                    CharacterAnimationPose.FallPoseSpeed,
                    CharacterAnimationPose.JumpPoseSpeed,
                    CharacterAnimationPose.JumpSpeed,
                }));
            Assert.That(dash.speed, Is.EqualTo(1f));
            Assert.That(dash.speedParameterActive, Is.True);
            Assert.That(dash.speedParameter, Is.EqualTo(CharacterAnimationParameters.DashPlayback));
            Assert.That(dash.cycleOffset, Is.EqualTo(0f).Within(0.001f));
            Assert.That(
                locomotion.transitions.First(transition => transition.destinationState == dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            Assert.That(
                air.transitions.First(transition => transition.destinationState == dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            var dashExit = dash.transitions.First(transition => transition.destinationState == air);
            Assert.That(dashExit.hasExitTime, Is.False);
            Assert.That(dashExit.duration, Is.EqualTo(CharacterAnimationPose.DashExitBlend).Within(0.001f));
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsDashing), Is.True);
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsGrounded), Is.True);
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);

            var backstep = State(machine, "Backstep");
            var placed = machine.states.ToDictionary(child => child.state.name, child => child.position);
            Assert.That(Vector3.Distance(placed["Backstep"], placed["Dash"]), Is.GreaterThan(120f));
            Assert.That(backstep.motion.name, Is.EqualTo("DashBackward_S"));
            Assert.That(backstep.speed, Is.EqualTo(0f));
            Assert.That(backstep.cycleOffset, Is.EqualTo(CharacterAnimationPose.BackstepHold).Within(0.001f));
            Assert.That(
                backstep.transitions.First(transition => transition.destinationState == dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            var backstepEnter = locomotion.transitions.First(transition => transition.destinationState == backstep);
            Assert.That(backstepEnter.hasExitTime, Is.False);
            Assert.That(backstepEnter.duration, Is.EqualTo(CharacterAnimationPose.DashEnterBlend).Within(0.001f));
            Assert.That(backstepEnter.conditions.Any(condition => condition.mode == AnimatorConditionMode.If && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);
            Assert.That(backstepEnter.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsDashing), Is.True);
            var backstepExit = backstep.transitions.First(transition => transition.destinationState == locomotion);
            Assert.That(backstepExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);
            var airExit = locomotion.transitions.First(transition => transition.destinationState == air);
            Assert.That(airExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);

            var upper = controller.layers[1].stateMachine;
            var empty = State(upper, "Empty");
            var swing = State(upper, "Swing");
            var block = State(upper, "Block");
            Assert.That(upper.defaultState, Is.SameAs(empty));
            Assert.That(swing.speed, Is.EqualTo(1f).Within(0.001f));
            Assert.That(swing.speedParameterActive, Is.True);
            Assert.That(swing.speedParameter, Is.EqualTo(CharacterAnimationParameters.SwingPlayback));
            Assert.That(controller.layers[1].blendingMode, Is.EqualTo(AnimatorLayerBlendingMode.Override));
            Assert.That(controller.layers[2].avatarMask, Is.Null);
            var mask = controller.layers[1].avatarMask;
            Assert.That(mask, Is.Not.Null);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers), Is.True);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers), Is.True);
            AssertTransition(empty, swing, AnimatorConditionMode.If, CharacterAnimationParameters.IsSwinging);
            AssertTransition(empty, block, AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsSwinging);
            Assert.That(upper.anyStateTransitions, Is.Empty);
            Assert.That(controller.layers[2].stateMachine.defaultState.name, Is.EqualTo("Death"));
        }

        [Test]
        public void CreateOverride_ReplacesTheSwingAndKeepsTheSharedController()
        {
            var set = new PlayerAnimatorClipSet
            {
                Idle = Clip("Idle", 1f, loop: true),
                Run = Clip("Run_S", 0.8f, loop: true),
                Jump = Clip("Jump_S", 0.4f, loop: false),
                Fall = Clip("Fall", 0.6f, loop: true),
                Dash = Clip("DashForward_S", 0.36f, loop: false),
                Backstep = Clip("DashBackward_S", 0.36f, loop: false),
                Attack = Clip("Attack1", 1f, strikeAt: 0.4f),
                MoveAttack = Clip("MoveAttack_S", 0.8f, loop: false),
                Block = Clip("Block", 1f, loop: true),
                Death = Clip("Death", 1.2f, loop: false),
            };
            var controller = PlayerAnimatorBuilder.BuildController(set, this.controllerPath);
            var replacement = Clip("Attack2", 0.5f, strikeAt: 0.2f);
            AssetDatabase.AddObjectToAsset(replacement, controller);

            var over = PlayerAnimatorBuilder.CreateOverride(
                controller,
                TempDirectory + "/Temp.overrideController",
                replacement);

            Assert.That(over.runtimeAnimatorController, Is.SameAs(controller));
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            over.GetOverrides(pairs);
            Assert.That(pairs.Exists(pair => pair.Key.name == "Attack1" && pair.Value == replacement), Is.True);
            Assert.That(pairs.Exists(pair => pair.Key.name == "MoveAttack_S"), Is.False);
            Assert.That(
                pairs.Exists(pair => pair.Key.name == "Idle" && (pair.Value == null || pair.Value == pair.Key)),
                Is.True);
        }

        private static void AssertTransition(AnimatorState source, AnimatorState destination, AnimatorConditionMode mode, string parameter)
        {
            var transition = source.transitions.First(candidate => candidate.destinationState == destination);
            Assert.That(transition.hasExitTime, Is.False);
            Assert.That(transition.interruptionSource, Is.EqualTo(TransitionInterruptionSource.Destination));
            Assert.That(transition.conditions.Any(condition => condition.mode == mode && condition.parameter == parameter), Is.True);
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name)
        {
            return machine.states.Select(child => child.state).First(state => state.name == name);
        }

        private static AnimationClip Clip(string name, float length, bool loop = false, float strikeAt = -1f)
        {
            var clip = new AnimationClip { name = name, frameRate = 30f };
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, length, 0.01f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (strikeAt >= 0f)
            {
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent { time = strikeAt, functionName = "OnHit" },
                });
            }

            return clip;
        }
    }
}
