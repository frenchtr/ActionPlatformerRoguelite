using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players.Tests.EditMode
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
            public bool IsDefeated => false;
        }
    }
}
