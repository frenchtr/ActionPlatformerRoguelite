using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.Tests.EditMode
{
    public sealed class PlayerBodyTests
    {
        [Test]
        public void PlayerBody_ExposesRootAndDefeatOnly()
        {
            var go = new GameObject("PlayerBody");
            try
            {
                var player = go.AddComponent<PlayerCharacter>();
                IPlayer body = player;

                Assert.That(body.Root, Is.EqualTo(go.transform));
                Assert.That(body.IsDefeated, Is.False);
                Assert.That(typeof(IPlayer).GetProperty("Health"), Is.Null);
                Assert.That(typeof(IPlayer).GetProperty("GoldWallet"), Is.Null);
                Assert.That(typeof(IPlayer).GetProperty("RunHost"), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
