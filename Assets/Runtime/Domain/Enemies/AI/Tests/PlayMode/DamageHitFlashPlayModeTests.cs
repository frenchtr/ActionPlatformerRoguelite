using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class DamageHitFlashPlayModeTests
    {
        private const float Duration = 0.12f;

        private ScriptableSignalBus bus;
        private Material material;
        private GameObject victim;
        private GameObject other;
        private HealthBehaviour victimHealth;
        private DamageHitFlash flash;
        private Renderer renderer;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var shader = Shader.Find("Synty/Generic_Basic");
            if (shader == null || shader.FindPropertyIndex("_HitFlash") < 0)
            {
                Assert.Ignore("Synty/Generic_Basic with _HitFlash is not available in this player.");
            }

            this.material = new Material(shader);
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.victim = this.CreateEntity("Victim", out this.victimHealth, out this.flash, out this.renderer);
            this.other = this.CreateEntity("Other", out _, out _, out _);
            this.victim.SetActive(true);
            this.other.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Tween.StopAll();
            if (this.victim != null)
            {
                Object.Destroy(this.victim);
            }

            if (this.other != null)
            {
                Object.Destroy(this.other);
            }

            if (this.material != null)
            {
                Object.Destroy(this.material);
            }

            if (this.bus != null)
            {
                Object.Destroy(this.bus);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator DamagedSignal_FlashesThenReturnsToZero()
        {
            this.victimHealth.Health.TakeDamage(null, 10f, null);
            Assert.That(Read(this.renderer), Is.EqualTo(1f).Within(0.001f));

            yield return new WaitForSeconds(Duration + 0.08f);

            Assert.That(Read(this.renderer), Is.EqualTo(0f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator OtherDamageAndHealthSpend_DoNotFlash()
        {
            var otherHealth = this.other.GetComponent<HealthBehaviour>();
            otherHealth.Health.TakeDamage(null, 10f, null);
            ((ISignalBus)this.bus).Publish(new HealthSpentSignal
            {
                Target = this.victimHealth,
                Amount = 10f,
            });

            yield return null;

            Assert.That(Read(this.renderer), Is.EqualTo(0f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator SecondHit_RestartsTheFlash()
        {
            this.victimHealth.Health.TakeDamage(null, 10f, null);
            yield return new WaitForSeconds(Duration * 0.5f);

            var mid = Read(this.renderer);
            Assert.That(mid, Is.LessThan(0.75f));
            Assert.That(mid, Is.GreaterThan(0.15f));

            this.victimHealth.Health.TakeDamage(null, 10f, null);
            Assert.That(Read(this.renderer), Is.EqualTo(1f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator Disable_ClearsTheFlash()
        {
            this.victimHealth.Health.TakeDamage(null, 10f, null);
            Assert.That(Read(this.renderer), Is.EqualTo(1f).Within(0.001f));

            this.flash.enabled = false;

            Assert.That(Read(this.renderer), Is.EqualTo(0f).Within(0.001f));
            yield return null;
        }

        private GameObject CreateEntity(
            string name,
            out HealthBehaviour health,
            out DamageHitFlash hitFlash,
            out Renderer body)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            health = root.AddComponent<HealthBehaviour>();
            hitFlash = root.AddComponent<DamageHitFlash>();
            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(root.transform, false);
            body = bodyObject.AddComponent<MeshRenderer>();
            body.sharedMaterial = this.material;
            SetField(health, "signalBus", this.bus);
            SetField(hitFlash, "signalBus", this.bus);
            SetField(hitFlash, "healthBehaviour", health);
            SetField(hitFlash, "flashDuration", Duration);
            return root;
        }

        private static float Read(Renderer target)
        {
            var block = new MaterialPropertyBlock();
            target.GetPropertyBlock(block);
            return block.GetFloat("_HitFlash");
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
