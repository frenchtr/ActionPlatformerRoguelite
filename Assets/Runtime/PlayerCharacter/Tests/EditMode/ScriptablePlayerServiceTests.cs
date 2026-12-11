using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.Tests.EditMode
{
    public class ScriptablePlayerServiceTests
    {
        [Test]
        public void BindAndClear_ExposeAndReleasePlayer()
        {
            var service = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            var goA = new GameObject("PlayerA");
            var goB = new GameObject("PlayerB");
            try
            {
                var playerA = goA.AddComponent<FakePlayer>();
                var playerB = goB.AddComponent<FakePlayer>();
                service.Bind(playerA);
                Assert.AreSame(playerA, service.Player);

                service.Clear(playerB);
                Assert.AreSame(playerA, service.Player);

                service.Clear(playerA);
                Assert.IsNull(service.Player);
            }
            finally
            {
                Object.DestroyImmediate(goA);
                Object.DestroyImmediate(goB);
                Object.DestroyImmediate(service);
            }
        }

        private sealed class FakePlayer : MonoBehaviour, IPlayer
        {
            public Transform Root => this.transform;
            public HealthBehaviour Health => null;
            public RunHostBehaviour RunHost => null;
            public GoldWalletBehaviour GoldWallet => null;
        }
    }
}
