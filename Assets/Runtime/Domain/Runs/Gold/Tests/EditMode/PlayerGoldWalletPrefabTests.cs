using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs.Gold
{
    public class PlayerGoldWalletPrefabTests
    {
        private const string PlayerPrefabPath = "Assets/Runtime/Content/Players/PlayerCharacter.prefab";

        [Test]
        public void PlayerPrefab_WiresGoldWalletBehaviour_SoRunsCanBindGold()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PlayerPrefabPath);

            var behaviours = prefab.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                Assert.That(behaviours[i], Is.Not.Null, $"{PlayerPrefabPath} has a missing script.");
            }

            var wallet = prefab.GetComponent<GoldWalletBehaviour>();
            Assert.That(wallet, Is.Not.Null, "Player prefab must carry GoldWalletBehaviour so Runs can bind Gold.");

            var player = prefab.GetComponent<PlayerCharacter>();
            Assert.That(player, Is.Not.Null);
            var serialized = new SerializedObject(player);
            Assert.That(
                serialized.FindProperty("goldWallet").objectReferenceValue,
                Is.SameAs(wallet),
                "PlayerCharacter.goldWallet must point at the Runs wallet on the body.");
        }
    }
}
