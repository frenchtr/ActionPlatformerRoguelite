using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes.SignatureAbility
{
    public class SignatureAbilityPresenterTests
    {
        [Test]
        public void Refresh_ListsEveryCatalogEntry_AndMarksTheEquippedDefault()
        {
            var service = CreateService();
            var catalog = CreateCatalog();
            var view = new FakeView();
            var presenter = new SignatureAbilityPresenter(view, service, catalog);
            presenter.Initialize();

            Assert.That(view.Rows, Has.Count.EqualTo(2));
            Assert.That(view.Rows[0].Id, Is.EqualTo(SignatureAbilityIds.Default));
            Assert.That(view.Rows[0].IsEquipped, Is.True);
            Assert.That(view.Rows[0].Icon, Is.Null);
            Assert.That(view.Rows[1].Id, Is.EqualTo("test-slash"));
            Assert.That(view.Rows[1].IsEquipped, Is.False);
            Assert.That(view.Status, Is.EqualTo(SignatureAbilityPresenter.NextRunStatus));

            presenter.Dispose();
            Object.DestroyImmediate(service);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void EquipClick_PersistsAndRequestsASwap()
        {
            var path = Path.Combine(Path.GetTempPath(), $"signature-presenter-{Guid.NewGuid():N}.json");
            var service = CreateService();
            service.Initialize(new MetaProgressFileStore(path));
            var catalog = CreateCatalog();
            var view = new FakeView();
            string swapped = null;
            var presenter = new SignatureAbilityPresenter(
                view,
                service,
                catalog,
                onEquipped: id => swapped = id);
            presenter.Initialize();

            view.Click("test-slash");

            Assert.That(service.EquippedSignatureAbilityId, Is.EqualTo("test-slash"));
            Assert.That(swapped, Is.EqualTo("test-slash"));
            Assert.That(view.Rows[0].IsEquipped, Is.False);
            Assert.That(view.Rows[1].IsEquipped, Is.True);
            Assert.That(view.Status, Is.EqualTo(SignatureAbilityPresenter.NextRunStatus));

            service.Dispose();
            var reloaded = CreateService();
            reloaded.Initialize(new MetaProgressFileStore(path));
            Assert.That(reloaded.EquippedSignatureAbilityId, Is.EqualTo("test-slash"));

            presenter.Dispose();
            reloaded.Dispose();
            Object.DestroyImmediate(service);
            Object.DestroyImmediate(reloaded);
            Object.DestroyImmediate(catalog);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static MetaProgressionService CreateService()
        {
            var service = ScriptableObject.CreateInstance<MetaProgressionService>();
            SetField(service, "upgrades", Array.Empty<MetaUpgradeDefinition>());
            return service;
        }

        private static SignatureAbilityCatalog CreateCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<SignatureAbilityCatalog>();
            SetField(catalog, "entries", new[]
            {
                Entry(SignatureAbilityIds.Default, "Skyfall", "Leave the floor, pick a landing, plunge, and hold a superhero landing that blasts foes away."),
                Entry("test-slash", "Test Slash", "A test ability."),
            });
            return catalog;
        }

        private static SignatureAbilityEntry Entry(string id, string displayName, string description)
        {
            var entry = new SignatureAbilityEntry();
            SetField(entry, "id", id);
            SetField(entry, "displayName", displayName);
            SetField(entry, "description", description);
            return entry;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeView : ISignatureAbilityView
        {
            public event Action<string> EquipClicked;

            public event Action CloseClicked;

            public string Status { get; private set; }

            public List<SignatureAbilityRowPresentation> Rows { get; private set; }

            public void Show()
            {
            }

            public void Hide()
            {
            }

            public void SetStatus(string status)
            {
                this.Status = status;
            }

            public void SetRows(IReadOnlyList<SignatureAbilityRowPresentation> rows)
            {
                this.Rows = new List<SignatureAbilityRowPresentation>(rows);
            }

            public void Click(string id)
            {
                this.EquipClicked?.Invoke(id);
            }
        }
    }
}
