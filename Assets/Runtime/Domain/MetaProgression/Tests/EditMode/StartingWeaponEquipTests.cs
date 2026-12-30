using System.IO;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class StartingWeaponEquipTests
    {
        private string tempPath;

        [SetUp]
        public void SetUp()
        {
            this.tempPath = Path.Combine(Path.GetTempPath(), $"starting-weapon-tests-{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(this.tempPath))
            {
                File.Delete(this.tempPath);
            }
        }

        [Test]
        public void EmptySave_ResolvesToFirstCatalogWeapon_AndRejectsUnknownId()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var starter = CreateWeapon("starter_weapon", "Starter Sword");
            var service = CreateService(wallet, starter);
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            Assert.That(service.EquippedStartingWeaponId, Is.EqualTo("starter_weapon"));
            Assert.That(service.TryEquipStartingWeapon("missing"), Is.False);
            Assert.That(service.EquippedStartingWeaponId, Is.EqualTo("starter_weapon"));
            Assert.That(service.TryEquipStartingWeapon("starter_weapon"), Is.True);
            Assert.That(service.EquippedStartingWeaponId, Is.EqualTo("starter_weapon"));

            service.Dispose();
        }

        [Test]
        public void TryEquip_SurvivesALaterWalletSave()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var starter = CreateWeapon("starter_weapon", "Starter Sword");
            var heavy = CreateWeapon("heavy", "Heavy Blade");
            var service = CreateService(wallet, starter, heavy);
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            Assert.That(service.TryEquipStartingWeapon("heavy"), Is.True);
            wallet.Add(7);
            service.Dispose();

            var reloaded = CreateService(wallet, starter, heavy);
            reloaded.Initialize(new MetaProgressFileStore(this.tempPath));
            Assert.That(reloaded.EquippedStartingWeaponId, Is.EqualTo("heavy"));

            var saved = JsonUtility.FromJson<MetaProgressData>(File.ReadAllText(this.tempPath));
            Assert.That(saved.equippedWeaponId, Is.EqualTo("heavy"));
            Assert.That(saved.balance, Is.EqualTo(7));
            reloaded.Dispose();
        }

        [Test]
        public void LegacyIds_ResolveToTheRenamedWeapons()
        {
            File.WriteAllText(
                this.tempPath,
                JsonUtility.ToJson(new MetaProgressData
                {
                    equippedWeaponId = "placeholder_cleaver",
                    balance = 4,
                }));

            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var sword = CreateWeapon("shortsword", "Shortsword");
            var cleaver = CreateWeapon("cleaver", "Cleaver");
            var service = CreateService(wallet, sword, cleaver);
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            Assert.That(service.EquippedStartingWeaponId, Is.EqualTo("cleaver"));
            Assert.That(service.EquippedStartingWeapon.DisplayName, Is.EqualTo("Cleaver"));

            service.Dispose();
        }

        private static MetaProgressionService CreateService(
            MetaCurrencyWallet wallet,
            params StartingWeaponDefinition[] weapons)
        {
            var catalog = ScriptableObject.CreateInstance<StartingWeaponCatalog>();
            SetField(catalog, "weapons", weapons);
            var service = ScriptableObject.CreateInstance<MetaProgressionService>();
            SetField(service, "wallet", wallet);
            SetField(service, "startingWeapons", catalog);
            return service;
        }

        private static StartingWeaponDefinition CreateWeapon(string id, string displayName)
        {
            var weapon = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            weapon.name = id;
            SetField(weapon, "id", id);
            SetField(weapon, "displayName", displayName);
            SetField(weapon, "description", displayName);
            return weapon;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
