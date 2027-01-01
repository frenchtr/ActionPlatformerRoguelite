using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonPlayerPrefabTests
    {
        private const string PlayerPrefabPath = "Assets/Runtime/Content/Players/PlayerCharacter.prefab";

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
