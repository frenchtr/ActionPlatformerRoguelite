using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonPlayerPrefabTests
    {
        private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";

        [Test]
        public void PlayerPrefab_CarriesTheRuleInterpreter()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(player, Is.Not.Null);

            var rules = player.GetComponent<BoonRulesBehaviour>();
            Assert.That(rules, Is.Not.Null);
            Assert.That(
                new SerializedObject(rules).FindProperty("signalBus").objectReferenceValue,
                Is.Not.Null);

            Assert.That(player.GetComponent<DefenseWindowGrace>(), Is.Not.Null);
            Assert.That(player.GetComponent<AbilityRoomSeal>(), Is.Not.Null);
        }
    }
}
