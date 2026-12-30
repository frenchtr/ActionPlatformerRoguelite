using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon
{
    public sealed class StartingWeaponPresenter
    {
        private readonly IStartingWeaponView view;
        private readonly IMetaProgressionService metaProgression;
        private readonly Action onCloseRequested;
        private readonly Action<StartingWeaponDefinition> onEquipped;

        public StartingWeaponPresenter(
            IStartingWeaponView view,
            IMetaProgressionService metaProgression,
            Action onCloseRequested = null,
            Action<StartingWeaponDefinition> onEquipped = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.metaProgression = metaProgression ?? throw new ArgumentNullException(nameof(metaProgression));
            this.onCloseRequested = onCloseRequested;
            this.onEquipped = onEquipped;
        }

        public void Initialize()
        {
            this.view.EquipClicked += this.OnEquipClicked;
            this.view.CloseClicked += this.OnCloseClicked;
            this.Refresh();
        }

        public void Dispose()
        {
            this.view.EquipClicked -= this.OnEquipClicked;
            this.view.CloseClicked -= this.OnCloseClicked;
        }

        public void Refresh()
        {
            var catalog = this.metaProgression.StartingWeapons;
            var equippedId = this.metaProgression.EquippedStartingWeaponId;
            var rows = new List<StartingWeaponRowPresentation>(catalog?.Count ?? 0);
            if (catalog != null)
            {
                for (var i = 0; i < catalog.Count; i++)
                {
                    var weapon = catalog[i];
                    if (weapon == null)
                    {
                        continue;
                    }

                    rows.Add(new StartingWeaponRowPresentation
                    {
                        Id = weapon.Id,
                        Title = weapon.DisplayName,
                        Description = weapon.Description,
                        IsEquipped = string.Equals(weapon.Id, equippedId, StringComparison.Ordinal),
                    });
                }
            }

            this.view.SetRows(rows);
        }

        /// <summary>
        /// Hands the saved weapon to the live player.
        /// </summary>
        public void PushEquipped()
        {
            this.onEquipped?.Invoke(this.Find(this.metaProgression.EquippedStartingWeaponId));
        }

        private void OnEquipClicked(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return;
            }

            if (this.metaProgression.TryEquipStartingWeapon(weaponId))
            {
                this.Refresh();
                this.PushEquipped();
            }
        }

        private StartingWeaponDefinition Find(string weaponId)
        {
            var catalog = this.metaProgression.StartingWeapons;
            if (catalog == null || string.IsNullOrEmpty(weaponId))
            {
                return null;
            }

            for (var i = 0; i < catalog.Count; i++)
            {
                var weapon = catalog[i];
                if (weapon != null && string.Equals(weapon.Id, weaponId, StringComparison.Ordinal))
                {
                    return weapon;
                }
            }

            return null;
        }

        private void OnCloseClicked()
        {
            this.onCloseRequested?.Invoke();
        }
    }
}
