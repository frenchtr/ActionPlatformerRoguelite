using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class DeathMarkVisualTests
    {
        private const string TemplatePath = "Assets/Runtime/Content/Conditions/Templates/Marked for Death.asset";
        private const string PlayerPrefabPath = "Assets/Runtime/Content/Players/PlayerCharacter.prefab";

        private readonly List<GameObject> spawned = new();
        private ScriptableSignalBus bus;

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.spawned.Count; i++)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();
            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
                this.bus = null;
            }
        }

        [Test]
        public void ConditionAsset_IsVisibleAndUsesTheBoonIcon()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(TemplatePath);
            Assert.That(template, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Marked for Death"));
            Assert.That(template.Hidden, Is.False);
            Assert.That(template.PersistsUntilRemoved, Is.True);
            Assert.That(template.Icon, Is.Not.Null);
            Assert.That(template.Polarity, Is.EqualTo(ConditionPolarity.Negative));
        }

        [Test]
        public void PlayerPrefab_AssignsTheDeathMarkCondition()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var rules = player.GetComponent<BoonRulesBehaviour>();
            Assert.That(rules, Is.Not.Null);
            Assert.That(
                new SerializedObject(rules).FindProperty("deathMark").objectReferenceValue,
                Is.Not.Null);
        }

        [Test]
        public void Grant_AppliesTheDeathMarkConditionToOneEnemy()
        {
            var rig = this.CreateRig();
            rig.Rules.Grant(BoonRuleId.MarkedForDeath, 0f, 0f);

            Assert.That(rig.Rules.DeathMark, Is.Not.Null);
            Assert.That(CountMarked(rig.First, rig.Second), Is.EqualTo(1));
            Assert.That(HasMark(rig.Rules.DeathMark), Is.True);
        }

        [Test]
        public void Grant_StillMarksAnEnemyWhenNearbyCollidersOverflowTheOldBuffer()
        {
            var rig = this.CreateRig();
            for (var i = 0; i < 24; i++)
            {
                var clutter = new GameObject($"DeathMarkClutter{i}");
                clutter.transform.position = rig.Rules.transform.position + new Vector3(0.2f * i, 0f, 0f);
                clutter.AddComponent<BoxCollider>();
                this.spawned.Add(clutter);
            }

            Physics.SyncTransforms();
            rig.Rules.Grant(BoonRuleId.MarkedForDeath, 0f, 0f);

            Assert.That(rig.Rules.DeathMark, Is.Not.Null);
            Assert.That(CountMarked(rig.First, rig.Second), Is.EqualTo(1));
        }

        [Test]
        public void Kill_MovesTheDeathMarkConditionToTheNextEnemy()
        {
            var rig = this.CreateRig();
            rig.Rules.Grant(BoonRuleId.MarkedForDeath, 0f, 0f);
            var marked = rig.Rules.DeathMark as HealthBehaviour;
            Assert.That(marked, Is.Not.Null);

            marked.Health.Spend(null, 100f);
            InvokePrivate(rig.Rules, "Update");

            Assert.That(HasMark(marked), Is.False);
            Assert.That(rig.Rules.DeathMark, Is.Not.Null);
            Assert.That(rig.Rules.DeathMark, Is.Not.SameAs(marked));
            Assert.That(HasMark(rig.Rules.DeathMark), Is.True);
        }

        [Test]
        public void Clear_RemovesTheDeathMarkCondition()
        {
            var rig = this.CreateRig();
            rig.Rules.Grant(BoonRuleId.MarkedForDeath, 0f, 0f);
            var marked = rig.Rules.DeathMark;
            Assert.That(HasMark(marked), Is.True);

            rig.Rules.Clear();

            Assert.That(rig.Rules.DeathMark, Is.Null);
            Assert.That(HasMark(marked), Is.False);
            Assert.That(CountMarked(rig.First, rig.Second), Is.EqualTo(0));
        }

        private Rig CreateRig()
        {
            var origin = new Vector3(12000f, 0f, 0f);
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.bus.Initialize();

            var owner = this.CreateBody("DeathMarkOwner", origin);
            var rules = owner.AddComponent<BoonRulesBehaviour>();
            SetField(rules, "signalBus", this.bus);
            SetField(
                rules,
                "deathMark",
                AssetDatabase.LoadAssetAtPath<ConditionTemplate>(TemplatePath));

            var first = this.CreateEnemy("DeathMarkEnemyA", origin + new Vector3(2f, 0f, 0f));
            var second = this.CreateEnemy("DeathMarkEnemyB", origin + new Vector3(-2f, 0f, 0f));
            owner.SetActive(true);
            first.SetActive(true);
            second.SetActive(true);
            Physics.SyncTransforms();

            return new Rig
            {
                Rules = rules,
                First = first.GetComponent<HealthBehaviour>(),
                Second = second.GetComponent<HealthBehaviour>(),
            };
        }

        private GameObject CreateBody(string name, Vector3 position)
        {
            var body = new GameObject(name);
            body.SetActive(false);
            body.transform.position = position;
            this.spawned.Add(body);
            var health = body.AddComponent<HealthBehaviour>();
            SetField(health, "signalBus", this.bus);
            InvokePrivate(health, "Awake");
            return body;
        }

        private GameObject CreateEnemy(string name, Vector3 position)
        {
            var enemy = this.CreateBody(name, position);
            var collider = enemy.AddComponent<BoxCollider>();
            collider.size = Vector3.one;
            var bank = enemy.AddComponent<ConditionBank>();
            bank.AssignSignalBus(this.bus);
            return enemy;
        }

        private static int CountMarked(HealthBehaviour first, HealthBehaviour second)
        {
            var count = 0;
            if (HasMark(first))
            {
                count++;
            }

            if (HasMark(second))
            {
                count++;
            }

            return count;
        }

        private static bool HasMark(IHasHealth target)
        {
            if (target is not Component component || component == null)
            {
                return false;
            }

            var bank = component.GetComponent<ConditionBank>();
            return bank != null && bank.Count(AssetDatabase.LoadAssetAtPath<ConditionTemplate>(TemplatePath)) > 0;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, name);
            method.Invoke(target, null);
        }

        private sealed class Rig
        {
            public BoonRulesBehaviour Rules;
            public HealthBehaviour First;
            public HealthBehaviour Second;
        }
    }
}
