using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityEquipCooldownTests
    {
        private const string CatalogPath = "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset";
        private const float CasterDefaultCooldown = 3.5f;
        private const float LongerAuthoredCooldown = 8f;
        private const int ChargePool = 3;

        [TearDown]
        public void TearDown()
        {
            DestroyNamed("SignatureAbilityPulseFeedback");
            DestroyNamed("ArcFeedback");
            DestroyNamed("RollingThunderFeedback");
        }

        [Test]
        public void EquipAndCast_PulseArcAndRollingThunder_StillSucceed()
        {
            AssertCatalogAbilityCanEquipAndCast(SignatureAbilityIds.Pulse);
            AssertCatalogAbilityCanEquipAndCast(SignatureAbilityIds.Arc);
            AssertCatalogAbilityCanEquipAndCast(SignatureAbilityIds.RollingThunder);
        }

        [Test]
        public void Equip_LongerAuthoredCooldown_KeepsDurationAfterEquip()
        {
            var caster = CreateCasterWithMana(out _, 200f);
            Assert.That(caster.CooldownDuration, Is.EqualTo(CasterDefaultCooldown).Within(0.001f));

            var ability = CreateCooldownAbility("LongCooldown", LongerAuthoredCooldown, caster.transform);
            caster.AdoptAbility(ability);

            Assert.That(caster.ActiveAbility, Is.SameAs(ability));
            Assert.That(ability.CooldownCost, Is.Not.Null);
            Assert.That(ability.CooldownCost.Duration, Is.EqualTo(LongerAuthoredCooldown).Within(0.001f));
            Assert.That(caster.CooldownDuration, Is.EqualTo(LongerAuthoredCooldown).Within(0.001f));

            Object.DestroyImmediate(caster.gameObject);
        }

        [Test]
        public void Equip_LongerAuthoredCooldown_KeepsDurationAfterReset()
        {
            var caster = CreateCasterWithMana(out _, 200f);
            var ability = CreateCooldownAbility("LongCooldown", LongerAuthoredCooldown, caster.transform);
            caster.AdoptAbility(ability);

            caster.Reset();

            Assert.That(caster.ActiveAbility.CooldownCost.Duration, Is.EqualTo(LongerAuthoredCooldown).Within(0.001f));
            Assert.That(caster.CooldownDuration, Is.EqualTo(LongerAuthoredCooldown).Within(0.001f));

            Object.DestroyImmediate(caster.gameObject);
        }

        [Test]
        public void Equip_ChargeAbility_KeepsChargePoolAfterEquip()
        {
            var caster = CreateCasterWithMana(out _, 200f);
            var ability = CreateChargeAbility("ChargeAbility", ChargePool, rechargeDuration: 8f, caster.transform);

            caster.AdoptAbility(ability);

            Assert.That(caster.ActiveAbility, Is.SameAs(ability));
            Assert.That(ability.ChargeCost, Is.Not.Null);
            Assert.That(ability.ChargeCost.MaxCharges, Is.EqualTo(ChargePool));
            Assert.That(ability.ChargeCost.Charges, Is.EqualTo(ChargePool));
            Assert.That(ability.CooldownCost, Is.Null);

            Assert.That(caster.TryCast(), Is.True);
            Assert.That(ability.ChargeCost.Charges, Is.EqualTo(ChargePool - 1));
            Assert.That(ability.ChargeCost.MaxCharges, Is.EqualTo(ChargePool));

            Object.DestroyImmediate(caster.gameObject);
        }

        [Test]
        public void Cast_AfterEquip_SpendsMana()
        {
            var caster = CreateCasterWithMana(out var mana, 200f);
            var catalog = LoadCatalog();

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.Arc), Is.True);
            var manaCost = caster.ActiveAbility.ManaCost;
            Assert.That(manaCost, Is.Not.Null);
            var before = mana.Current.Value;

            Assert.That(TryCastAllowingEditModeFeedback(caster), Is.True);
            Assert.That(mana.Current.Value, Is.EqualTo(before - manaCost.Amount).Within(0.001f));

            Object.DestroyImmediate(caster.gameObject);
        }

        private static void AssertCatalogAbilityCanEquipAndCast(string abilityId)
        {
            var caster = CreateCasterWithMana(out var mana, 200f);
            var catalog = LoadCatalog();

            if (string.Equals(caster.EquippedAbilityId, abilityId, System.StringComparison.Ordinal))
            {
                Assert.That(
                    SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.Arc),
                    Is.True);
            }

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, abilityId), Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(abilityId));
            Assert.That(caster.ActiveAbility, Is.Not.Null);

            var manaCost = caster.ActiveAbility.ManaCost;
            Assert.That(manaCost, Is.Not.Null, abilityId);
            var before = mana.Current.Value;
            Assert.That(TryCastAllowingEditModeFeedback(caster), Is.True, abilityId);
            Assert.That(mana.Current.Value, Is.EqualTo(before - manaCost.Amount).Within(0.001f), abilityId);

            Object.DestroyImmediate(caster.gameObject);
        }

        private static bool TryCastAllowingEditModeFeedback(AbilityCasterModule caster)
        {
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            return caster.TryCast();
        }

        private static AbilityCasterModule CreateCasterWithMana(out Mana mana, float maximumMana)
        {
            var bus = new SignalBus();
            var root = new GameObject("Caster");
            var manaHost = root.AddComponent<ManaHost>();
            mana = manaHost.Init(bus, maximumMana);
            var caster = root.AddComponent<AbilityCasterModule>();
            InvokeAwake(caster);
            return caster;
        }

        private static void DestroyNamed(string objectName)
        {
            GameObject found;
            while ((found = GameObject.Find(objectName)) != null)
            {
                Object.DestroyImmediate(found);
            }
        }

        private static void InvokeAwake(AbilityCasterModule caster)
        {
            typeof(AbilityCasterModule)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(caster, null);
        }

        private static SignatureAbilityCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }

        private static Ability CreateCooldownAbility(string name, float cooldownDuration, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ability = go.AddComponent<Ability>();
            go.AddComponent<PressTrigger>();
            var cooldown = go.AddComponent<CooldownCost>();
            cooldown.SetDuration(cooldownDuration);
            go.AddComponent<InstantDelivery>();
            ability.AutoBindFromSiblings();
            return ability;
        }

        private static Ability CreateChargeAbility(
            string name,
            int maxCharges,
            float rechargeDuration,
            Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ability = go.AddComponent<Ability>();
            go.AddComponent<PressTrigger>();
            var charges = go.AddComponent<ChargeCost>();
            charges.Configure(maxCharges, rechargeDuration);
            go.AddComponent<InstantDelivery>();
            ability.AutoBindFromSiblings();
            return ability;
        }

        private sealed class ManaHost : MonoBehaviour, IHasMana
        {
            public Mana Mana { get; private set; }

            IMana IHasMana.Mana => this.Mana;

            public Mana Init(ISignalBus signalBus, float maximum)
            {
                this.Mana = new Mana(this, signalBus, maximum);
                return this.Mana;
            }

            private void OnDestroy()
            {
                this.Mana?.Dispose();
            }
        }
    }
}
