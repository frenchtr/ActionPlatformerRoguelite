using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MeleeDefense
{
    public class ParryDeflectRiposteTests
    {
        private GameObject enemyGo;
        private GameObject playerGo;
        private MeleeSlashBehaviour slash;
        private RiposteVulnerabilityBehaviour riposte;
        private ScriptableSignalBus signalBus;
        private HealthBehaviour enemyHealth;
        private AttackModule attack;

        [SetUp]
        public void SetUp()
        {
            this.signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.signalBus.Initialize();

            this.enemyGo = new GameObject("Enemy");
            this.enemyGo.SetActive(false);
            this.enemyHealth = this.enemyGo.AddComponent<HealthBehaviour>();
            SetPrivate(this.enemyHealth, "signalBus", this.signalBus);
            SetPrivate(this.enemyHealth, "baseMaximum", 100f);
            this.riposte = this.enemyGo.AddComponent<RiposteVulnerabilityBehaviour>();
            SetPrivate(this.riposte, "signalBus", this.signalBus);
            SetPrivate(this.riposte, "vulnerabilityDuration", 0.5f);
            this.slash = this.enemyGo.AddComponent<MeleeSlashBehaviour>();
            SetPrivate(this.slash, "signalBus", this.signalBus);
            SetPrivate(this.slash, "isParryable", true);
            SetPrivate(this.slash, "preImpactDefenseWindowDuration", 0.22f);
            SetPrivate(this.slash, "selfHealth", this.enemyHealth);

            InvokeMessage(this.enemyHealth, "Awake");
            InvokeMessage(this.riposte, "Awake");
            InvokeMessage(this.slash, "Awake");
            this.enemyGo.SetActive(true);
            InvokeMessage(this.riposte, "OnEnable");

            this.playerGo = new GameObject("Player");
            this.playerGo.SetActive(false);
            this.attack = this.playerGo.AddComponent<AttackModule>();
            SetPrivate(this.attack, "damage", 20f);
            SetPrivate(this.attack, "riposteDamageMultiplier", 1.5f);
            SetPrivate(this.attack, "parryRange", 5f);
            InvokeMessage(this.attack, "Awake");
            this.playerGo.SetActive(true);

            this.enemyGo.transform.position = new Vector3(1.5f, 0f, 0f);
            this.playerGo.transform.position = Vector3.zero;
        }

        [TearDown]
        public void TearDown()
        {
            if (this.enemyGo != null)
            {
                Object.DestroyImmediate(this.enemyGo);
            }

            if (this.playerGo != null)
            {
                Object.DestroyImmediate(this.playerGo);
            }

            if (this.signalBus != null)
            {
                Object.DestroyImmediate(this.signalBus);
            }
        }

        [Test]
        public void Deflect_CancelsAttack_AndArmsRiposteVulnerability()
        {
            this.BeginTelegraph(telegraphDuration: 0.5f);
            this.AdvanceSchedulerIntoParryWindow();

            Assert.That(this.slash.IsParryWindowOpen, Is.True);
            Assert.That(this.slash.TryDeflect(this.attack), Is.True);
            Assert.That(this.slash.IsRunning, Is.False);
            Assert.That(this.riposte.IsRiposteVulnerable, Is.True);
        }

        [Test]
        public void AttackDuringVulnerability_IsRiposteWithBonusDamage()
        {
            this.BeginTelegraph(0.5f);
            this.AdvanceSchedulerIntoParryWindow();
            Assert.That(this.slash.TryDeflect(this.attack), Is.True);

            var amount = RiposteDamage.Resolve(
                20f,
                this.attack.RiposteDamageMultiplier,
                this.riposte,
                out var wasRiposte);

            Assert.That(wasRiposte, Is.True);
            Assert.That(amount, Is.EqualTo(30f));
            this.enemyHealth.Health.TakeDamage(this.attack, amount, null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(70f));
            Assert.That(this.riposte.IsRiposteVulnerable, Is.False);
        }

        [Test]
        public void AttackAfterVulnerabilityClosed_IsNormalDamage()
        {
            this.riposte.ArmRiposteVulnerability(0.2f);
            this.riposte.Tick(0.25f);
            Assert.That(this.riposte.IsRiposteVulnerable, Is.False);

            var amount = RiposteDamage.Resolve(
                20f,
                this.attack.RiposteDamageMultiplier,
                this.riposte,
                out var wasRiposte);

            Assert.That(wasRiposte, Is.False);
            Assert.That(amount, Is.EqualTo(20f));
            this.enemyHealth.Health.TakeDamage(this.attack, amount, null);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void EarlyAttack_DoesNotDeflect_OrArmRiposte()
        {
            this.BeginTelegraph(0.5f);
            // Still early telegraph — outside 0.22s pre-impact window.
            Assert.That(this.slash.IsParryWindowOpen, Is.False);
            Assert.That(this.slash.TryDeflect(this.attack), Is.False);
            Assert.That(this.slash.IsRunning, Is.True);
            Assert.That(this.riposte.IsRiposteVulnerable, Is.False);
        }

        [Test]
        public void ParryAttempt_ThroughActiveRegistry_DeflectsAndArmsRiposte()
        {
            this.BeginTelegraph(0.5f);
            this.AdvanceSchedulerIntoParryWindow();
            Assert.That(AICombatBehaviourBase.ActiveParryableAttacks, Does.Contain(this.slash));

            var ok = ParryAttempt.TryDeflectNearest(
                this.playerGo.transform.position,
                facingSign: 1,
                maxRange: 5f,
                AICombatBehaviourBase.ActiveParryableAttacks,
                this.attack,
                out var deflected);

            Assert.That(ok, Is.True);
            Assert.That(deflected, Is.SameAs(this.slash));
            Assert.That(this.slash.IsRunning, Is.False);
            Assert.That(this.riposte.IsRiposteVulnerable, Is.True);
        }

        [Test]
        public void CancelWithoutDeflect_DoesNotArmRiposte()
        {
            this.BeginTelegraph(0.5f);
            this.AdvanceSchedulerIntoParryWindow();
            this.slash.Cancel();

            Assert.That(this.slash.IsRunning, Is.False);
            Assert.That(this.riposte.IsRiposteVulnerable, Is.False);
        }

        private void BeginTelegraph(float telegraphDuration)
        {
            var method = typeof(AICombatBehaviourBase).GetMethod(
                "BeginScheduledAttack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(this.slash, new object[] { telegraphDuration, 0.2f, 0.1f });
            Assert.That(this.slash.IsRunning, Is.True);
        }

        private void AdvanceSchedulerIntoParryWindow()
        {
            var scheduler = GetPrivate<TelegraphAttackScheduler>(this.slash, "scheduler");
            // 0.5 telegraph, 0.22 window → enter window after 0.3s elapsed (remaining 0.2).
            while (!scheduler.IsInPreImpactDefenseWindow && scheduler.Phase == AttackExecutionPhase.Telegraph)
            {
                scheduler.Tick(0.05f);
            }

            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.True);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static T GetPrivate<T>(object target, string fieldName)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            return (T)field.GetValue(target);
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }
    }
}
