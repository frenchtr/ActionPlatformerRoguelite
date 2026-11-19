using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class CharacterModuleDiscoveryTests
    {
        [Test]
        public void GetComponents_IncludesSignatureAbilityWhenItIsACharacterModule()
        {
            var go = new GameObject("Player");
            go.AddComponent<MoveModule>();
            go.AddComponent<AttackModule>();
            go.AddComponent<SignatureAbilityBehaviour>();

            var modules = go.GetComponents<CharacterModule>();

            Assert.That(modules, Has.Some.TypeOf<SignatureAbilityBehaviour>());
            Assert.That(modules, Has.Some.TypeOf<AttackModule>());
            Assert.That(modules.Length, Is.GreaterThanOrEqualTo(3));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void StaleSerializedModules_WouldOmitAbility_UntilRediscovered()
        {
            var go = new GameObject("Player");
            var move = go.AddComponent<MoveModule>();
            var attack = go.AddComponent<AttackModule>();
            go.AddComponent<SignatureAbilityBehaviour>();

            // Simulates a prefab/scene modules[] baked before ability became a CharacterModule.
            CharacterModule[] stale = { move, attack };
            Assert.That(stale, Has.None.TypeOf<SignatureAbilityBehaviour>());

            var rediscovered = go.GetComponents<CharacterModule>();
            Assert.That(rediscovered, Has.Some.TypeOf<SignatureAbilityBehaviour>());

            Object.DestroyImmediate(go);
        }
    }
}
