using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class PlayerAnimatorClipSelectionTests
    {
        [Test]
        public void ResolveClips_PrefersStationaryKnightClips()
        {
            var clips = PlayerAnimatorBuilder.ResolveClips();

            Assert.That(clips.IsComplete, Is.True);
            Assert.That(clips.UsedStandIn, Is.False);
            Assert.That(AssetDatabase.GetAssetPath(clips.Attack), Does.Contain("Knight Warrior"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Attack), Does.Contain("Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Dash), Does.Contain("Knight Warrior"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Dash), Does.Contain("DashForward_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.DashTravel), Does.Contain("Knight@DashForward.FBX"));
            Assert.That(AssetDatabase.GetAssetPath(clips.DashTravel), Does.Not.Contain("_S"));
            Assert.That(DashRootMotion.HorizontalSpeed(clips.DashTravel), Is.GreaterThan(DashRootMotion.DeltaEpsilon));
            Assert.That(AssetDatabase.GetAssetPath(clips.Backstep), Does.Contain("Knight@DashBackward.FBX"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Plunge), Does.Contain("Knight@Jump-Attack1.FBX"));
            Assert.That(AssetDatabase.GetAssetPath(clips.MoveAttack), Does.Contain("MoveAttack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Run), Does.Contain("Knight@Run."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Jump), Does.Contain("Knight@Jump."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Idle), Does.Not.Contain("Sheathed"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Fall), Does.Contain("Knight@Fall."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Block), Does.Contain("Knight@Block."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Death), Does.Contain("Knight@Death."));
            Assert.That(clips.Attack.length, Is.GreaterThan(0.2f));
            Assert.That(AssetDatabase.GetAssetPath(clips.Riposte), Does.Contain("Knight@SpecialAttack1.FBX"));
            Assert.That(AssetDatabase.GetAssetPath(clips.AttackSecond), Does.Contain("Attack2_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.AttackThird), Does.Contain("Attack3_S"));
            Assert.That(clips.AttackSecond, Is.Not.SameAs(clips.Attack));
            Assert.That(clips.AttackThird, Is.Not.SameAs(clips.AttackSecond));
            Assert.That(clips.Run.length, Is.GreaterThan(0.2f));
        }

        [Test]
        public void PlayerPrefab_AssignsTheRiposteClip()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAnimatorBuilder.PlayerPrefabPath);
            var serialized = new SerializedObject(prefab.GetComponent<CharacterAnimator>());
            var swing = serialized.FindProperty("swingClip").objectReferenceValue as AnimationClip;
            var riposte = serialized.FindProperty("riposteClip").objectReferenceValue as AnimationClip;

            Assert.That(AssetDatabase.GetAssetPath(swing), Does.Contain("Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(riposte), Does.Contain("Knight@SpecialAttack1.FBX"));
        }

        [Test]
        public void PlayerPrefab_AssignsTheThreeChainClips()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAnimatorBuilder.PlayerPrefabPath);
            var serialized = new SerializedObject(prefab.GetComponent<CharacterAnimator>());
            var first = serialized.FindProperty("chainAttack").objectReferenceValue as AnimationClip;
            var second = serialized.FindProperty("chainAttackSecond").objectReferenceValue as AnimationClip;
            var third = serialized.FindProperty("chainAttackThird").objectReferenceValue as AnimationClip;

            Assert.That(AssetDatabase.GetAssetPath(first), Does.Contain("Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(second), Does.Contain("Attack2_S"));
            Assert.That(AssetDatabase.GetAssetPath(third), Does.Contain("Attack3_S"));
        }

        [Test]
        public void PlayerController_PlaysTheInPlaceDash()
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                PlayerAnimatorBuilder.ControllerPath);
            Assert.That(controller, Is.Not.Null);
            var machines = controller.layers[0].stateMachine.stateMachines.Select(child => child.stateMachine);
            var dashMachine = machines.First(state => state.name == "Dash");
            var locomotionMachine = machines.First(state => state.name == "Locomotion");
            var knight = CharacterAnimationParameters.WeaponStateName(CharacterAnimationParameters.KnightWeapon);
            var dash = dashMachine.states.Select(child => child.state).First(state => state.name == knight);
            var locomotion = locomotionMachine.states.Select(child => child.state).First(state => state.name == knight);

            Assert.That(dash.speedParameterActive, Is.True);
            Assert.That(dash.speedParameter, Is.EqualTo(CharacterAnimationParameters.DashPlayback));
            Assert.That(dash.cycleOffset, Is.EqualTo(0f).Within(0.001f));
            Assert.That(AssetDatabase.GetAssetPath(dash.motion), Does.Contain("DashForward_S"));
            Assert.That(
                locomotion.transitions.First(transition => transition.destinationStateMachine == dashMachine).duration,
                Is.EqualTo(CharacterAnimationPose.DashRootEnterBlend).Within(0.001f));
        }

        [Test]
        public void TravelClip_FrontLoadsHorizontalTravel()
        {
            var clips = PlayerAnimatorBuilder.ResolveClips();
            var curve = DashTravelSampler.Sample(clips.DashTravel);
            var end = DashRootMotion.CurveEnd(curve);

            Assert.That(end, Is.GreaterThan(0.01f));
            Assert.That(curve.Evaluate(0.5f), Is.GreaterThan(end * 0.75f));
        }

        [Test]
        public void PlayerPrefab_StoresTheSampledDashCurve()
        {
            PlayerAnimatorBuilder.BakeDashTravel();
            var clips = PlayerAnimatorBuilder.ResolveClips();
            var sampled = DashTravelSampler.Sample(clips.DashTravel);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAnimatorBuilder.PlayerPrefabPath);
            var stored = new SerializedObject(prefab.GetComponent<DashModule>())
                .FindProperty("travel")
                .animationCurveValue;

            Assert.That(DashRootMotion.CurveEnd(stored), Is.EqualTo(DashRootMotion.CurveEnd(sampled)).Within(0.02f));
            Assert.That(stored.Evaluate(0.5f), Is.EqualTo(sampled.Evaluate(0.5f)).Within(0.05f));
        }

        [Test]
        public void ResolvePack_PicksEachStartingWeaponFamily()
        {
            var swordsman = PlayerAnimatorBuilder.ResolvePack("Swordsman Warrior Mecanim Animation Pack", "Swordsman");
            var cleaver = PlayerAnimatorBuilder.ResolvePack("Hammer Warrior Mecanim Animation Pack", "Hammer");
            var greatsword = PlayerAnimatorBuilder.ResolvePack("2 Handed Warrior Mecanim Animation Pack", "2Handed");
            var bow = PlayerAnimatorBuilder.ResolveArcher();

            Assert.That(swordsman.IsComplete, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(swordsman.Attack), Does.Contain("Swordsman@Attack1."));
            Assert.That(AssetDatabase.GetAssetPath(swordsman.Attack), Does.Not.Contain("Attack1_S"));
            Assert.That(cleaver.IsComplete, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(cleaver.Attack), Does.Contain("Hammer@Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(cleaver.Block), Does.Contain("Hammer@Block."));
            Assert.That(greatsword.IsComplete, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(greatsword.Attack), Does.Contain("2Handed@Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(greatsword.Idle), Does.Contain("2Handed@Idle."));
            Assert.That(AssetDatabase.GetAssetPath(greatsword.Backstep), Does.Contain("2Handed@DashBackward.FBX"));
            Assert.That(bow.IsComplete, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(bow.Attack), Does.Contain("Archer@RangeAttack1.FBX"));
            Assert.That(AssetDatabase.GetAssetPath(bow.Idle), Does.Contain("Archer@Idle1."));
            Assert.That(AssetDatabase.GetAssetPath(bow.Run), Does.Contain("Archer@Run."));
        }

        [Test]
        public void PlayerController_HoldsTheBackwardHopOnBackstep()
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(PlayerAnimatorBuilder.ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(
                controller.parameters.Any(parameter => parameter.name == CharacterAnimationParameters.IsBackstepping && parameter.type == AnimatorControllerParameterType.Bool),
                Is.True);
            var backstepMachine = controller.layers[0].stateMachine.stateMachines
                .Select(child => child.stateMachine)
                .First(state => state.name == "Backstep");
            var backstep = backstepMachine.states
                .Select(child => child.state)
                .First(state => state.name == CharacterAnimationParameters.WeaponStateName(CharacterAnimationParameters.KnightWeapon));
            Assert.That(AssetDatabase.GetAssetPath(backstep.motion), Does.Contain("Knight@DashBackward.FBX"));
            Assert.That(backstep.speed, Is.EqualTo(0f));
            Assert.That(backstep.cycleOffset, Is.EqualTo(CharacterAnimationPose.BackstepHold).Within(0.001f));
            Assert.That(controller.layers[0].stateMachine.states.Any(child => child.state.name == "MoveSwing"), Is.False);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "IsMoveSwinging"), Is.False);
            var mask = controller.layers[1].avatarMask;
            Assert.That(mask, Is.Not.Null);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg), Is.False);
            Assert.That(mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.True);
        }

        [Test]
        public void CharacterOverrides_ShareThePlayerController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerAnimatorBuilder.ControllerPath);
            AssertOverride("Assets/Runtime/Enemy/MeleeEnemy.overrideController", controller, "Attack2");
            AssertOverride("Assets/Runtime/Elite/Elite.overrideController", controller, "Attack3");
            AssertOverride("Assets/Runtime/Boss/Boss.overrideController", controller, "SpecialAttack2");
        }

        private static void AssertOverride(string path, RuntimeAnimatorController controller, string clipName)
        {
            var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            Assert.That(over, Is.Not.Null, path);
            Assert.That(over.runtimeAnimatorController, Is.SameAs(controller));
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            over.GetOverrides(pairs);
            Assert.That(
                pairs.Exists(pair => pair.Value != null && pair.Value != pair.Key && pair.Value.name.Contains(clipName)),
                Is.True,
                path);
        }
    }
}
