using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.SignatureAbility
{
    public sealed class SignatureAbilityPresenter
    {
        private readonly ISignatureAbilityView view;
        private readonly IMetaProgressionService metaProgression;
        private readonly SignatureAbilityCatalog catalog;
        private readonly Action<string> onEquipped;
        private readonly Action onCloseRequested;

        public SignatureAbilityPresenter(
            ISignatureAbilityView view,
            IMetaProgressionService metaProgression,
            SignatureAbilityCatalog catalog,
            Action<string> onEquipped = null,
            Action onCloseRequested = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.metaProgression = metaProgression ?? throw new ArgumentNullException(nameof(metaProgression));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.onEquipped = onEquipped;
            this.onCloseRequested = onCloseRequested;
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

        internal const string NextRunStatus = "Equipped for the next run.";

        public void Refresh()
        {
            var equippedId = this.catalog.ResolveId(this.metaProgression.EquippedSignatureAbilityId);
            var rows = new List<SignatureAbilityRowPresentation>();
            var entries = this.catalog.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.Id))
                {
                    continue;
                }

                rows.Add(new SignatureAbilityRowPresentation
                {
                    Id = entry.Id,
                    Title = entry.DisplayName,
                    Description = entry.Description,
                    IsEquipped = string.Equals(entry.Id, equippedId, StringComparison.Ordinal),
                });
            }

            this.view.SetStatus(NextRunStatus);
            this.view.SetRows(rows);
        }

        private void OnEquipClicked(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId))
            {
                return;
            }

            var resolved = this.catalog.ResolveId(abilityId);
            this.metaProgression.EquipSignatureAbility(resolved);
            this.onEquipped?.Invoke(resolved);
            this.Refresh();
        }

        private void OnCloseClicked()
        {
            this.onCloseRequested?.Invoke();
        }
    }
}
