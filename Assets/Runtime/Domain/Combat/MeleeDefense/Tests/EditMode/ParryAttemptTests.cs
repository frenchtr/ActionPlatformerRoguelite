using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MeleeDefense
{
    public class ParryAttemptTests
    {
        private sealed class FakeParryable : IParryableAttack
        {
            public bool WindowOpen;
            public bool Deflected;
            public Vector3 WorldPosition { get; set; }
            public CombatMoveId MoveId => CombatMoveId.MeleeSlash;
            public bool IsParryWindowOpen => this.WindowOpen;
            public bool IsInPreImpactDefenseWindow => this.WindowOpen;
            public float RemainingPreImpactDefenseWindow => this.WindowOpen ? 0.1f : 0f;

            public bool TryDeflect(Component parrier)
            {
                if (!this.WindowOpen)
                {
                    return false;
                }

                this.WindowOpen = false;
                this.Deflected = true;
                return true;
            }
        }

        [Test]
        public void TryDeflectNearest_DeflectsFacingInWindowAttack()
        {
            var open = new FakeParryable
            {
                WindowOpen = true,
                WorldPosition = new Vector3(2f, 0f, 0f),
            };
            var closed = new FakeParryable
            {
                WindowOpen = false,
                WorldPosition = new Vector3(1f, 0f, 0f),
            };

            var ok = ParryAttempt.TryDeflectNearest(
                Vector3.zero,
                facingSign: 1,
                maxRange: 3f,
                new List<IParryableAttack> { closed, open },
                parrier: null,
                out var deflected);

            Assert.That(ok, Is.True);
            Assert.That(deflected, Is.SameAs(open));
            Assert.That(open.Deflected, Is.True);
        }

        [Test]
        public void TryDeflectNearest_FailsOutsideWindowOrRange()
        {
            var far = new FakeParryable
            {
                WindowOpen = true,
                WorldPosition = new Vector3(10f, 0f, 0f),
            };
            var early = new FakeParryable
            {
                WindowOpen = false,
                WorldPosition = new Vector3(1f, 0f, 0f),
            };

            var ok = ParryAttempt.TryDeflectNearest(
                Vector3.zero,
                facingSign: 1,
                maxRange: 2.5f,
                new List<IParryableAttack> { far, early },
                parrier: null,
                out var deflected);

            Assert.That(ok, Is.False);
            Assert.That(deflected, Is.Null);
        }

        [Test]
        public void TryDeflectNearest_PrefersFacingSide()
        {
            var behind = new FakeParryable
            {
                WindowOpen = true,
                WorldPosition = new Vector3(-1f, 0f, 0f),
            };
            var ahead = new FakeParryable
            {
                WindowOpen = true,
                WorldPosition = new Vector3(1.5f, 0f, 0f),
            };

            var ok = ParryAttempt.TryDeflectNearest(
                Vector3.zero,
                facingSign: 1,
                maxRange: 3f,
                new List<IParryableAttack> { behind, ahead },
                parrier: null,
                out var deflected);

            Assert.That(ok, Is.True);
            Assert.That(deflected, Is.SameAs(ahead));
            Assert.That(ahead.Deflected, Is.True);
            Assert.That(behind.Deflected, Is.False);
        }
    }
}
