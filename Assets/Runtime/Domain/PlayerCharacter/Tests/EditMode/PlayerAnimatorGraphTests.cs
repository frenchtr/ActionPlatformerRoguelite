using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class PlayerAnimatorGraphTests
    {
        private const string TempDirectory = "Assets/Runtime/Content/PlayerCharacter/Tests/EditMode/TempAnimator";
        private string controllerPath;

        [SetUp]
        public void SetUp()
        {
            this.controllerPath = TempDirectory + "/TempPlayer.controller";
            if (AssetDatabase.IsValidFolder(TempDirectory))
            {
                AssetDatabase.DeleteAsset(TempDirectory);
            }

            EnsureFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode");
            AssetDatabase.CreateFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode", "TempAnimator");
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
            Assert.That(controller.layers, Has.Length.EqualTo(4));
            Assert.That(controller.layers[0].name, Is.EqualTo(CharacterAnimationParameters.BaseLayer));
            Assert.That(controller.layers[1].name, Is.EqualTo(CharacterAnimationParameters.UpperBodyLayer));
            Assert.That(controller.layers[1].defaultWeight, Is.EqualTo(0f));
            Assert.That(controller.layers[2].name, Is.EqualTo(CharacterAnimationParameters.DeathLayer));
            Assert.That(controller.layers[2].defaultWeight, Is.EqualTo(0f));
            Assert.That(controller.parameters.Any(parameter => parameter.name == CharacterAnimationParameters.WeaponType && parameter.type == AnimatorControllerParameterType.Int), Is.True);
            Assert.That(controller.layers[0].stateMachine.anyStateTransitions, Is.Empty);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "IsMoveSwinging"), Is.False);
            var machine = controller.layers[0].stateMachine;
            Assert.That(machine.stateMachines, Has.Length.EqualTo(4));
            Assert.That(
                machine.stateMachines.Select(child => child.stateMachine.name),
                Is.EquivalentTo(new[] { "Locomotion", "Airborne", "Dash", "Backstep" }));
            Assert.That(machine.entryTransitions, Has.Length.EqualTo(1));

            var locomotion = Machine(machine, "Locomotion");
            var air = Machine(machine, "Airborne");
            var dash = Machine(machine, "Dash");
            Assert.That(machine.entryTransitions[0].destinationStateMachine, Is.SameAs(locomotion));
            AssertNoAnyState(locomotion);
            var knightLocomotion = State(locomotion, CharacterAnimationParameters.WeaponStateName(0));
            Assert.That(knightLocomotion.speedParameter, Is.EqualTo(CharacterAnimationParameters.LocomotionPlayback));
            var grounded = (BlendTree)knightLocomotion.motion;
            Assert.That(grounded.children.Select(child => child.threshold), Is.EqualTo(new[] { 0f, CharacterAnimationPose.SpeedDeadzone, CharacterAnimationPose.RunReferenceSpeed }));
            Assert.That(grounded.children[0].motion, Is.SameAs(grounded.children[1].motion));

            var airborne = (BlendTree)State(air, CharacterAnimationParameters.WeaponStateName(0)).motion;
            Assert.That(
                airborne.children.Select(child => child.threshold),
                Is.EqualTo(new[]
                {
                    CharacterAnimationPose.FallSpeed,
                    CharacterAnimationPose.FallPoseSpeed,
                    CharacterAnimationPose.JumpPoseSpeed,
                    CharacterAnimationPose.JumpSpeed,
                }));
            var knightDash = State(dash, CharacterAnimationParameters.WeaponStateName(0));
            Assert.That(knightDash.speed, Is.EqualTo(1f));
            Assert.That(knightDash.speedParameterActive, Is.True);
            Assert.That(knightDash.speedParameter, Is.EqualTo(CharacterAnimationParameters.DashPlayback));
            Assert.That(knightDash.cycleOffset, Is.EqualTo(0f).Within(0.001f));
            Assert.That(
                TransitionTo(knightLocomotion, dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            Assert.That(
                TransitionTo(State(air, CharacterAnimationParameters.WeaponStateName(0)), dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            var dashExit = TransitionTo(knightDash, air);
            Assert.That(dashExit.hasExitTime, Is.False);
            Assert.That(dashExit.interruptionSource, Is.EqualTo(TransitionInterruptionSource.Destination));
            Assert.That(dashExit.duration, Is.EqualTo(CharacterAnimationPose.DashExitBlend).Within(0.001f));
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsDashing), Is.True);
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsGrounded), Is.True);
            Assert.That(dashExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);

            var backstep = Machine(machine, "Backstep");
            var placed = machine.stateMachines.ToDictionary(child => child.stateMachine.name, child => child.position);
            Assert.That(Vector3.Distance(placed["Backstep"], placed["Dash"]), Is.GreaterThan(120f));
            var knightBackstep = State(backstep, CharacterAnimationParameters.WeaponStateName(0));
            Assert.That(knightBackstep.motion.name, Is.EqualTo("DashBackward_S"));
            Assert.That(knightBackstep.speed, Is.EqualTo(0f));
            Assert.That(knightBackstep.cycleOffset, Is.EqualTo(CharacterAnimationPose.BackstepHold).Within(0.001f));
            Assert.That(
                TransitionTo(knightBackstep, dash).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
            var backstepEnter = TransitionTo(knightLocomotion, backstep);
            Assert.That(backstepEnter.hasExitTime, Is.False);
            Assert.That(backstepEnter.duration, Is.EqualTo(CharacterAnimationPose.DashEnterBlend).Within(0.001f));
            Assert.That(backstepEnter.conditions.Any(condition => condition.mode == AnimatorConditionMode.If && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);
            Assert.That(backstepEnter.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsDashing), Is.True);
            var backstepExit = TransitionTo(knightBackstep, locomotion);
            Assert.That(backstepExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);
            var airExit = TransitionTo(knightLocomotion, air);
            Assert.That(airExit.conditions.Any(condition => condition.mode == AnimatorConditionMode.IfNot && condition.parameter == CharacterAnimationParameters.IsBackstepping), Is.True);

            var upper = controller.layers[1].stateMachine;
            var empty = State(upper, "Empty");
            var swing = Machine(upper, "Swing");
            var block = Machine(upper, "Block");
            Assert.That(upper.defaultState, Is.SameAs(empty));
            var knightSwing = State(swing, CharacterAnimationParameters.WeaponStateName(0));
            Assert.That(knightSwing.speed, Is.EqualTo(1f).Within(0.001f));
            Assert.That(knightSwing.speedParameterActive, Is.True);
            Assert.That(knightSwing.speedParameter, Is.EqualTo(CharacterAnimationParameters.SwingPlayback));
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
            Assert.That(controller.layers[3].name, Is.EqualTo(CharacterAnimationParameters.BowArmsLayer));
            Assert.That(controller.layers[3].syncedLayerIndex, Is.EqualTo(1));
            Assert.That(controller.layers[3].defaultWeight, Is.EqualTo(0f));
            Assert.That(controller.layers[3].blendingMode, Is.EqualTo(AnimatorLayerBlendingMode.Override));
            var bowArms = controller.layers[3].avatarMask;
            Assert.That(bowArms, Is.Not.Null);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root), Is.False);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body), Is.False);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), Is.False);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg), Is.False);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.True);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.True);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm), Is.True);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers), Is.True);
            Assert.That(bowArms.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers), Is.True);
            AssertTransition(empty, swing, AnimatorConditionMode.If, CharacterAnimationParameters.IsSwinging);
            AssertTransition(empty, block, AnimatorConditionMode.IfNot, CharacterAnimationParameters.IsSwinging);
            Assert.That(upper.anyStateTransitions, Is.Empty);
            AssertNoAnyState(swing);
            var death = Machine(controller.layers[2].stateMachine, "Death");
            Assert.That(controller.layers[2].stateMachine.entryTransitions[0].destinationStateMachine, Is.SameAs(death));
            Assert.That(State(death, CharacterAnimationParameters.WeaponStateName(0)).motion.name, Is.EqualTo("Death"));
            Assert.That(State(locomotion, CharacterAnimationParameters.SelectState).writeDefaultValues, Is.False);
        }

        [Test]
        public void BuildController_OrdersWeaponEntryByAscendingType()
        {
            var knight = ClipSet("Knight");
            var swordsman = ClipSet("Swordsman");
            var cleaver = ClipSet("Hammer");
            var greatsword = ClipSet("TwoHanded");
            var controller = PlayerAnimatorBuilder.BuildController(
                knight,
                this.controllerPath,
                new[] { swordsman, cleaver, greatsword });

            var swing = Machine(controller.layers[1].stateMachine, "Swing");
            var select = State(swing, CharacterAnimationParameters.SelectState);
            var picks = select.transitions
                .Where(transition => transition.destinationState != null && transition.destinationState.name.StartsWith("Weapon"))
                .ToArray();
            Assert.That(
                picks.Select(transition => transition.conditions.Single().threshold),
                Is.EqualTo(new[] { 0f, 1f, 2f, 3f }));
            Assert.That(
                picks.All(transition =>
                    transition.hasExitTime == false
                    && transition.interruptionSource == TransitionInterruptionSource.Destination
                    && transition.conditions.Single().mode == AnimatorConditionMode.Equals
                    && transition.conditions.Single().parameter == CharacterAnimationParameters.WeaponType),
                Is.True);
            Assert.That(State(swing, "Weapon2").motion.name, Is.EqualTo("HammerAttack"));
            var leave = State(swing, "Weapon2").transitions.First(
                transition => transition.destinationState != null && transition.destinationState.name == CharacterAnimationParameters.SelectState);
            Assert.That(leave.conditions.Single().mode, Is.EqualTo(AnimatorConditionMode.NotEqual));
            Assert.That(leave.conditions.Single().threshold, Is.EqualTo(2f));
            Assert.That(leave.hasExitTime, Is.False);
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void AssertTransition(AnimatorState source, AnimatorStateMachine destination, AnimatorConditionMode mode, string parameter)
        {
            var transition = TransitionTo(source, destination);
            Assert.That(transition.hasExitTime, Is.False);
            Assert.That(transition.interruptionSource, Is.EqualTo(TransitionInterruptionSource.Destination));
            Assert.That(transition.conditions.Any(condition => condition.mode == mode && condition.parameter == parameter), Is.True);
        }

        private static AnimatorStateTransition TransitionTo(AnimatorState source, AnimatorStateMachine destination)
        {
            return source.transitions.First(candidate => candidate.destinationStateMachine == destination);
        }

        private static void AssertNoAnyState(AnimatorStateMachine machine)
        {
            Assert.That(machine.anyStateTransitions, Is.Empty);
        }

        private static AnimatorStateMachine Machine(AnimatorStateMachine parent, string name)
        {
            return parent.stateMachines.Select(child => child.stateMachine).First(machine => machine.name == name);
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name)
        {
            return machine.states.Select(child => child.state).First(state => state.name == name);
        }

        private static PlayerAnimatorClipSet ClipSet(string prefix)
        {
            return new PlayerAnimatorClipSet
            {
                Idle = Clip(prefix + "Idle", 1f, loop: true),
                Run = Clip(prefix + "Run", 0.8f, loop: true),
                Jump = Clip(prefix + "Jump", 0.4f, loop: false),
                Fall = Clip(prefix + "Fall", 0.6f, loop: true),
                Dash = Clip(prefix + "Dash", 0.36f, loop: false),
                Backstep = Clip(prefix + "Backstep", 0.36f, loop: false),
                Attack = Clip(prefix + "Attack", 1f, strikeAt: 0.4f),
                MoveAttack = Clip(prefix + "Move", 0.8f, loop: false),
                Block = Clip(prefix + "Block", 1f, loop: true),
                Death = Clip(prefix + "Death", 1.2f, loop: false),
            };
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
