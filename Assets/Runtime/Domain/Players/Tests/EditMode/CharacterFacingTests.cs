using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players.Tests.EditMode
{
    public class CharacterFacingTests
    {
        [TestCase("Assets/Runtime/Content/Encounters/Elite/Elite.prefab", "SM_Chr_Goblin_WarChief_01")]
        [TestCase("Assets/Runtime/Content/Encounters/Boss/Boss.prefab", "SM_Chr_Rock_Golem_01")]
        public void Character_YawsWithFacing(string path, string visualName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var character = instance.GetComponent<CharacterAnimator>();
                var movement = instance.GetComponent<CharacterMovementController>();
                var visual = VisualRoot(character);
                Assert.IsNotNull(visual, path);
                Assert.AreEqual(visualName, visual.name);

                movement.SnapFacingSign(-1);
                ApplyYaw(character);
                Assert.That(Mathf.DeltaAngle(visual.localEulerAngles.y, -90f), Is.EqualTo(0f).Within(0.5f));
                Assert.Greater(visual.localScale.x, 0f);

                movement.SnapFacingSign(1);
                ApplyYaw(character);
                Assert.That(Mathf.DeltaAngle(visual.localEulerAngles.y, 90f), Is.EqualTo(0f).Within(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Transform VisualRoot(CharacterAnimator character)
        {
            return typeof(CharacterAnimator)
                .GetField("visualRoot", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(character) as Transform;
        }

        private static void ApplyYaw(CharacterAnimator character)
        {
            typeof(CharacterAnimator)
                .GetMethod("ApplyVisualYaw", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(character, null);
        }
    }
}
