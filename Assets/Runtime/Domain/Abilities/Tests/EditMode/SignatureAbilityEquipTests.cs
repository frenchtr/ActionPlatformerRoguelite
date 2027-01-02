using System.IO;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SignatureAbilityEquipTests
    {
        private string tempPath;

        [SetUp]
        public void SetUp()
        {
            this.tempPath = Path.Combine(Path.GetTempPath(), $"signature-ability-{System.Guid.NewGuid():N}.json");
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
        public void CatalogAsset_ListsCurrentLoadoutAbilities()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Pulse, out _), Is.False);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Arc, out _), Is.False);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Skyfall, out var skyfall), Is.True);
            Assert.That(skyfall.DisplayName, Is.EqualTo("Skyfall"));
            Assert.That(skyfall.AbilityPrefab, Is.Not.Null);

            Assert.That(catalog.ResolveId(null), Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(catalog.ResolveId("missing-ability"), Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Pulse), Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Arc), Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(SignatureAbilityIds.Normalize("draft-burst"), Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(SignatureAbilityIds.Default, Is.EqualTo(SignatureAbilityIds.Skyfall));
        }

        [Test]
        public void Equip_ArcPrefab_UsesTheSharedRadiusAsForwardReach()
        {
            var caster = CreateCaster();
            caster.Initialize();

            var arcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/Abilities/Arc.prefab");
            Assert.That(arcPrefab, Is.Not.Null);
            var catalog = ScriptableObject.CreateInstance<SignatureAbilityCatalog>();
            SetField(catalog, "entries", new[]
            {
                CreateEntry(SignatureAbilityIds.Arc, "Arc", "Cut foes in front of you.", arcPrefab),
            });
            var radius = caster.Radius.Value;
            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.Arc), Is.True);
            Assert.That(caster.ActiveAbility, Is.Not.Null, "active ability missing after equip");

            var box = caster.ActiveAbility.GetComponent<ForwardBoxResolver>();
            Assert.That(box, Is.Not.Null, caster.ActiveAbility.name);
            Assert.That(box.ForwardOffset, Is.EqualTo(2.2f).Within(0.001f));
            var scaling = caster.ActiveAbility.GetComponent<AbilityScaling>();
            Assert.That(scaling, Is.Not.Null);
            Assert.That(scaling.ResolveRadius(caster.gameObject, box.ForwardOffset), Is.EqualTo(radius).Within(0.001f));
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.Arc));
            Assert.That(caster.ActiveAbility.GetComponent<ForwardBurstFeedbackEffect>(), Is.Not.Null);

            Object.DestroyImmediate(caster.gameObject);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void MissingSaveId_EquipsDefaultAbility_AndSecondEquipDoesNotSpawnAnother()
        {
            var caster = CreateCaster();
            caster.Initialize();
            var catalog = CreateCatalog(out _, out _);
            var service = CreateService();
            File.WriteAllText(this.tempPath, "{ \"balance\": 4, \"ownedUpgradeIds\": [] }");
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            Assert.That(service.EquippedSignatureAbilityId, Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, service.EquippedSignatureAbilityId), Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));
            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, service.EquippedSignatureAbilityId), Is.False);
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            Object.DestroyImmediate(caster.gameObject);
            Object.DestroyImmediate(catalog);
            service.Dispose();
            Object.DestroyImmediate(service);
        }

        [Test]
        public void PlayerCharacterPrefab_NestsSkyfallInsteadOfPulse()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/Players/PlayerCharacter.prefab");
            Assert.That(prefab, Is.Not.Null);
            var caster = prefab.GetComponent<AbilityCasterModule>();
            Assert.That(caster, Is.Not.Null);
            var identities = prefab.GetComponentsInChildren<SignatureAbilityIdentity>(true);
            Assert.That(identities, Has.Length.EqualTo(1));
            Assert.That(identities[0].Id, Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(identities[0].Id, Is.Not.EqualTo(SignatureAbilityIds.Pulse));
        }

        [Test]
        public void BareCaster_DoesNotSpawnPulseWhenNoCatalogPrefabIsAvailable()
        {
            var caster = CreateCaster();
            caster.Initialize();

            Assert.That(caster.ActiveAbility, Is.Null);
            Assert.That(caster.EquippedAbilityId, Is.Empty);
            Assert.That(CountAbilities(caster), Is.EqualTo(0));
            Assert.That(
                SignatureAbilityEquipper.Equip(caster, null, SignatureAbilityIds.Pulse),
                Is.False);
            Assert.That(caster.ActiveAbility, Is.Null);
            Assert.That(caster.EquippedAbilityId, Is.Not.EqualTo(SignatureAbilityIds.Pulse));
            Assert.That(CountAbilities(caster), Is.EqualTo(0));

            Object.DestroyImmediate(caster.gameObject);
        }

        [Test]
        public void Equip_RetiredOrMissingId_EquipsSkyfallWithoutSpawningPulse()
        {
            var caster = CreateCaster();
            caster.Initialize();
            var catalog = CreateCatalog(out var skyfallPrefab, out var slashPrefab);

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.Pulse), Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, "missing-ability"), Is.False);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            Object.DestroyImmediate(caster.gameObject);
            Object.DestroyImmediate(skyfallPrefab);
            Object.DestroyImmediate(slashPrefab);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void Equip_ReplacesTheActiveAbility_AndSameIdDoesNotSpawnAnother()
        {
            var caster = CreateCaster();
            var catalog = CreateCatalog(out var skyfallPrefab, out var slashPrefab);
            Assert.That(caster.EquippedAbilityId, Is.Empty);

            Assert.That(
                SignatureAbilityEquipper.Equip(caster, catalog, "test-slash"),
                Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo("test-slash"));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));
            Assert.That(caster.ActiveAbility.gameObject, Is.Not.SameAs(slashPrefab));

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, "test-slash"), Is.False);
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            Assert.That(SignatureAbilityEquipper.Equip(caster, catalog, SignatureAbilityIds.Default), Is.True);
            Assert.That(caster.EquippedAbilityId, Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));
            Assert.That(caster.ActiveAbility.gameObject, Is.Not.SameAs(skyfallPrefab));

            Object.DestroyImmediate(caster.gameObject);
            Object.DestroyImmediate(skyfallPrefab);
            Object.DestroyImmediate(slashPrefab);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void Save_RoundTripsEquippedId_WithoutDroppingBalanceOrOwnedUpgrades()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            SetField(upgrade, "id", "starting-gold");
            SetField(upgrade, "cost", 15);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(20);
            Assert.That(service.TryPurchase(upgrade), Is.True);
            service.EquipSignatureAbility("test-slash");

            service.Dispose();
            var reloaded = CreateService(wallet, upgrade);
            reloaded.Initialize(new MetaProgressFileStore(this.tempPath));

            Assert.That(reloaded.EquippedSignatureAbilityId, Is.EqualTo("test-slash"));
            Assert.That(reloaded.Owns("starting-gold"), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(5));

            reloaded.ClearOwnedUpgrades();
            Assert.That(reloaded.Owns("starting-gold"), Is.False);
            Assert.That(reloaded.EquippedSignatureAbilityId, Is.EqualTo("test-slash"));

            reloaded.Dispose();
            var afterClear = CreateService(wallet, upgrade);
            afterClear.Initialize(new MetaProgressFileStore(this.tempPath));
            Assert.That(afterClear.EquippedSignatureAbilityId, Is.EqualTo("test-slash"));
            Assert.That(afterClear.Owns("starting-gold"), Is.False);
            afterClear.Dispose();

            Object.DestroyImmediate(wallet);
            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(service);
            Object.DestroyImmediate(reloaded);
            Object.DestroyImmediate(afterClear);
        }

        [Test]
        public void ApplyForNewRun_LeavesTheEquippedAbilityAfterLoadoutReset()
        {
            var player = new GameObject("Player");
            var health = player.AddComponent<HealthBehaviour>();
            if (health.Health == null)
            {
                typeof(HealthBehaviour)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(health, null);
            }

            Assert.That(health.Health, Is.Not.Null);
            var gold = player.AddComponent<GoldWalletBehaviour>();
            var caster = player.GetComponent<AbilityCasterModule>();
            if (caster == null)
            {
                caster = player.AddComponent<AbilityCasterModule>();
            }

            var catalog = CreateCatalog(out var skyfallPrefab, out var slashPrefab);
            var service = CreateService();
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            service.EquipSignatureAbility("test-slash");

            var bootstrapGo = new GameObject("RunMetaBootstrap");
            var bootstrap = bootstrapGo.AddComponent<RunMetaBootstrap>();
            SetField(bootstrap, "metaProgression", service);
            SetField(bootstrap, "player", health);
            SetField(bootstrap, "goldWallet", gold);
            SetField(bootstrap, "signatureAbilityCatalog", catalog);

            bootstrap.ApplyForNewRun();
            Assert.That(caster.EquippedAbilityId, Is.EqualTo("test-slash"));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            caster.Reset();
            bootstrap.ApplyForNewRun();
            Assert.That(caster.EquippedAbilityId, Is.EqualTo("test-slash"));
            Assert.That(CountAbilities(caster), Is.EqualTo(1));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(bootstrapGo);
            Object.DestroyImmediate(skyfallPrefab);
            Object.DestroyImmediate(slashPrefab);
            Object.DestroyImmediate(catalog);
            service.Dispose();
            Object.DestroyImmediate(service);
        }

        private static AbilityCasterModule CreateCaster()
        {
            var root = new GameObject("Caster");
            return root.AddComponent<AbilityCasterModule>();
        }

        private static int CountAbilities(AbilityCasterModule caster)
        {
            return caster.AbilitiesRoot.GetComponentsInChildren<Ability>(true).Length;
        }

        private static SignatureAbilityCatalog CreateCatalog(out GameObject skyfallPrefab, out GameObject slashPrefab)
        {
            skyfallPrefab = CreateAbilityPrefab("SkyfallTemplate", SignatureAbilityIds.Default);
            slashPrefab = CreateAbilityPrefab("SlashTemplate", "test-slash");
            var catalog = ScriptableObject.CreateInstance<SignatureAbilityCatalog>();
            SetField(catalog, "entries", new[]
            {
                CreateEntry(SignatureAbilityIds.Default, "Skyfall", "Leave the floor, pick a landing, plunge, and hold a superhero landing that blasts foes away.", skyfallPrefab),
                CreateEntry("test-slash", "Test Slash", "A test ability.", slashPrefab),
            });
            return catalog;
        }

        private static GameObject CreateAbilityPrefab(string name, string id)
        {
            var go = new GameObject(name);
            go.AddComponent<Ability>();
            var identity = go.AddComponent<SignatureAbilityIdentity>();
            identity.Assign(id);
            return go;
        }

        private static SignatureAbilityEntry CreateEntry(
            string id,
            string displayName,
            string description,
            GameObject prefab)
        {
            var entry = new SignatureAbilityEntry();
            SetField(entry, "id", id);
            SetField(entry, "displayName", displayName);
            SetField(entry, "description", description);
            SetField(entry, "abilityPrefab", prefab);
            return entry;
        }

        private static MetaProgressionService CreateService(
            MetaCurrencyWallet wallet = null,
            params MetaUpgradeDefinition[] upgrades)
        {
            var service = ScriptableObject.CreateInstance<MetaProgressionService>();
            if (wallet != null)
            {
                SetField(service, "wallet", wallet);
            }

            SetField(service, "upgrades", upgrades ?? System.Array.Empty<MetaUpgradeDefinition>());
            return service;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
