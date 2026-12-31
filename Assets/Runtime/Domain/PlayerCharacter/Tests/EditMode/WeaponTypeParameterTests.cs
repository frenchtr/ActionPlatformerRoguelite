using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class WeaponTypeParameterTests
    {
        private const string TempDirectory = "Assets/Runtime/Content/PlayerCharacter/Tests/EditMode/TempWeaponType";
        private GameObject player;

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (AssetDatabase.IsValidFolder(TempDirectory))
            {
                AssetDatabase.DeleteAsset(TempDirectory);
            }
        }

        [Test]
        public void Apply_WritesHammerWhenTheCleaverSetIsEquipped()
        {
            EnsureFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode");
            AssetDatabase.CreateFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode", "TempWeaponType");
            var controller = PlayerAnimatorBuilder.BuildController(ClipSet(), TempDirectory + "/WeaponType.controller");
            this.player = new GameObject("Player");
            var animator = this.player.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            this.player.AddComponent<WeaponModule>();
            var weapon = new GameObject("Cleaver");
            weapon.transform.SetParent(this.player.transform, false);
            var set = weapon.AddComponent<WeaponAnimationSet>();
            var serialized = new SerializedObject(set);
            serialized.FindProperty("weaponType").intValue = CharacterAnimationParameters.HammerWeapon;
            serialized.FindProperty("swingStrikeTime").floatValue = 0.42f;
            serialized.FindProperty("moveSwingStrikeTime").floatValue = 0.61f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var character = this.player.AddComponent<CharacterAnimator>();
            character.Apply(0f);

            Assert.That(animator.GetInteger(CharacterAnimationParameters.WeaponType), Is.EqualTo(CharacterAnimationParameters.HammerWeapon));
        }

        [Test]
        public void Apply_WritesKnightWhenNoWeaponSetIsEquipped()
        {
            EnsureFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode");
            AssetDatabase.CreateFolder("Assets/Runtime/Content/PlayerCharacter/Tests/EditMode", "TempWeaponType");
            var controller = PlayerAnimatorBuilder.BuildController(ClipSet(), TempDirectory + "/WeaponType.controller");
            this.player = new GameObject("Player");
            var animator = this.player.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            this.player.AddComponent<WeaponModule>();
            var character = this.player.AddComponent<CharacterAnimator>();

            character.Apply(0f);

            Assert.That(animator.GetInteger(CharacterAnimationParameters.WeaponType), Is.EqualTo(CharacterAnimationParameters.KnightWeapon));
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

        private static PlayerAnimatorClipSet ClipSet()
        {
            return new PlayerAnimatorClipSet
            {
                Idle = Clip("Idle", true),
                Run = Clip("Run", true),
                Jump = Clip("Jump", false),
                Fall = Clip("Fall", true),
                Dash = Clip("Dash", false),
                Backstep = Clip("Backstep", false),
                Attack = Clip("Attack", false),
                MoveAttack = Clip("Move", false),
                Block = Clip("Block", true),
                Death = Clip("Death", false),
            };
        }

        private static AnimationClip Clip(string name, bool loop)
        {
            var clip = new AnimationClip { name = name, frameRate = 30f };
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 0.2f, 0.01f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }
    }
}
