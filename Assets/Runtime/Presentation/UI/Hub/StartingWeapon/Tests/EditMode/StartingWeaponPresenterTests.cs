using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.StartingWeapon
{
    public class StartingWeaponPresenterTests
    {
        [Test]
        public void Refresh_ShowsOneEquippedRow_AndChoosingItEquips()
        {
            var weapon = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            SetId(weapon, "starter_weapon", "Starter Sword", "A face-aimed swing.");
            var progression = new FakeProgression(weapon);
            var view = new FakeView();
            var presenter = new StartingWeaponPresenter(view, progression);
            presenter.Initialize();

            Assert.That(view.LastRows.Count, Is.EqualTo(1));
            Assert.That(view.LastRows[0].Id, Is.EqualTo("starter_weapon"));
            Assert.That(view.LastRows[0].Title, Is.EqualTo("Starter Sword"));
            Assert.That(view.LastRows[0].Description, Is.EqualTo("A face-aimed swing."));
            Assert.That(view.LastRows[0].IsEquipped, Is.True);

            view.Click("starter_weapon");

            Assert.That(progression.EquipCalls, Is.EqualTo(1));
            Assert.That(progression.LastEquipped, Is.EqualTo("starter_weapon"));
            Assert.That(view.LastRows[0].IsEquipped, Is.True);

            presenter.Dispose();
        }

        [Test]
        public void ChoosingAWeapon_PushesThatDefinition()
        {
            var sword = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            var bow = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            SetId(sword, "shortsword", "Shortsword", "A quick swing.");
            SetId(bow, "bow", "Bow", "Hold to draw.");
            var progression = new FakeProgression(sword, bow);
            var view = new FakeView();
            StartingWeaponDefinition pushed = null;
            var presenter = new StartingWeaponPresenter(
                view,
                progression,
                onEquipped: weapon => pushed = weapon);
            presenter.Initialize();

            view.Click("bow");

            Assert.That(pushed, Is.SameAs(bow));
            presenter.PushEquipped();
            Assert.That(pushed, Is.SameAs(bow));

            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(sword);
            UnityEngine.Object.DestroyImmediate(bow);
        }

        [Test]
        public void ChoosingGreatsword_EquipsIt_AndNotifiesWithThatDefinition()
        {
            var sword = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            SetId(sword, "shortsword", "Shortsword", "A quick cut.");
            var greatsword = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            SetId(
                greatsword,
                "greatsword",
                "Greatsword",
                "A slow overhead with the longest windup. The hit reaches farthest and hits hardest. It parries poorly.");
            var progression = new FakeProgression(sword, greatsword);
            var view = new FakeView();
            StartingWeaponDefinition notified = null;
            var presenter = new StartingWeaponPresenter(
                view,
                progression,
                onEquipped: weapon => notified = weapon);
            presenter.Initialize();

            view.Click("greatsword");

            Assert.That(progression.EquipCalls, Is.EqualTo(1));
            Assert.That(progression.LastEquipped, Is.EqualTo("greatsword"));
            Assert.That(notified, Is.SameAs(greatsword));
            Assert.That(view.LastRows[1].IsEquipped, Is.True);
            Assert.That(view.LastRows[0].IsEquipped, Is.False);

            presenter.Dispose();
            Object.DestroyImmediate(sword);
            Object.DestroyImmediate(greatsword);
        }

        private static void SetId(
            StartingWeaponDefinition weapon,
            string id,
            string displayName,
            string description)
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            weapon.GetType().GetField("id", flags)?.SetValue(weapon, id);
            weapon.GetType().GetField("displayName", flags)?.SetValue(weapon, displayName);
            weapon.GetType().GetField("description", flags)?.SetValue(weapon, description);
        }

        private sealed class FakeView : IStartingWeaponView
        {
            public List<StartingWeaponRowPresentation> LastRows { get; private set; } =
                new List<StartingWeaponRowPresentation>();

            public event System.Action<string> EquipClicked;

            public event System.Action CloseClicked
            {
                add { }
                remove { }
            }

            public void Show()
            {
            }

            public void Hide()
            {
            }

            public void SetRows(IReadOnlyList<StartingWeaponRowPresentation> rows)
            {
                this.LastRows = new List<StartingWeaponRowPresentation>(rows);
            }

            public void Click(string weaponId)
            {
                this.EquipClicked?.Invoke(weaponId);
            }
        }

        private sealed class FakeProgression : IMetaProgressionService
        {
            private readonly List<StartingWeaponDefinition> weapons;

            public FakeProgression(params StartingWeaponDefinition[] weapons)
            {
                this.weapons = new List<StartingWeaponDefinition>(weapons);
                this.Equipped = weapons.Length > 0 ? weapons[0].Id : string.Empty;
            }

            public int EquipCalls { get; private set; }

            public string LastEquipped { get; private set; }

            public string Equipped { get; private set; }

            public IReadOnlyList<MetaUpgradeDefinition> Upgrades =>
                new List<MetaUpgradeDefinition>();

            public IReadOnlyList<StartingWeaponDefinition> StartingWeapons => this.weapons;

            public string EquippedStartingWeaponId => this.Equipped;

            public string EquippedSignatureAbilityId => SignatureAbilityIds.Pulse;

            public void EquipSignatureAbility(string abilityId)
            {
            }

            public bool Owns(string upgradeId)
            {
                return false;
            }

            public bool IsRelicUnlocked(RelicDefinition relic)
            {
                return true;
            }

            public int GetAdditionalOfferingRerollsPerOffering()
            {
                return 0;
            }

            public bool TryPurchase(MetaUpgradeDefinition upgrade)
            {
                return false;
            }

            public bool TryGrant(MetaUpgradeDefinition upgrade)
            {
                return false;
            }

            public void ClearOwnedUpgrades()
            {
            }

            public IMetaEffectApplicator CreateEffectApplicator()
            {
                return null;
            }

            public void Save()
            {
            }

            public bool TryEquipStartingWeapon(string weaponId)
            {
                this.EquipCalls++;
                this.LastEquipped = weaponId;
                this.Equipped = weaponId;
                return true;
            }
        }
    }
}
