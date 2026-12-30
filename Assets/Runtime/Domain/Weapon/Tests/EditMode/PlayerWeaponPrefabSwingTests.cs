using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class PlayerWeaponPrefabSwingTests
    {
        private const string PlayerPrefabPath = "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab";

        [Test]
        public void PlayerPrefab_AttackEntersTheSwingWindup()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var instance = Object.Instantiate(prefab);
            instance.name = "PlayerWeaponPrefabSwing";
            try
            {
                var weapons = instance.transform.Find("Weapons");
                Assert.That(weapons, Is.Not.Null);
                Assert.That(weapons.childCount, Is.EqualTo(1), "Weapons child count");
                Assert.That(weapons.GetChild(0).name, Does.Contain("Shortsword"));

                var weapon = instance.GetComponent<WeaponModule>();
                Assert.That(weapon, Is.Not.Null);
                var ability = weapon.ActiveAbility;
                Assert.That(ability, Is.Not.Null, "WeaponModule has no ability.");
                Assert.That(ability.gameObject.name, Is.EqualTo("Swing"), ability.transform.parent.name);
                Assert.That(ability.Trigger, Is.Not.Null, ability.GetType().Name);

                // Edit mode does not send OnEnable. Play mode does, and that subscribes the trigger.
                typeof(Ability).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(ability, null);

                weapon.BeforeUpdate(new CharacterSimulationContext
                {
                    Command = new CharacterCommand { AttackDown = true },
                    FacingSign = 1,
                    DeltaTime = 0.016f,
                });

                Assert.That(ability.State, Is.EqualTo(AbilityState.Windup));
                Assert.That(weapon.TryCopySwingTiming(out var untilImpact, out _), Is.True);
                Assert.That(untilImpact, Is.GreaterThan(0f));

                var feedback = ability.GetComponent<SwingFeedback>();
                Assert.That(feedback, Is.Not.Null);
                Assert.That(feedback.SwingCue, Is.Not.Null);
                Assert.That(feedback.AudioService, Is.Not.Null);
                Assert.That(feedback.SwipeFeedback, Is.SameAs(instance.GetComponent<AttackSwipeFeedback>()));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
