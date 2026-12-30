using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary
{
    /// <summary>
    /// View-only binder for a single run-choice row on the summary screen.
    /// </summary>
    [Serializable]
    public sealed class RunChoiceRowView
    {
        [SerializeField]
        private Image iconImage;
        [SerializeField]
        private TMP_Text titleText;
        [SerializeField]
        private TMP_Text descriptionText;
        [SerializeField]
        private TMP_Text sourceText;

        public void Bind(RunChoiceSummary choice)
        {
            if (this.titleText != null)
            {
                this.titleText.text = choice.Title ?? string.Empty;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = choice.Description ?? string.Empty;
            }

            if (this.sourceText != null)
            {
                this.sourceText.text = FormatSource(choice.Source);
            }

            if (this.iconImage != null)
            {
                this.iconImage.sprite = choice.Icon;
                this.iconImage.enabled = choice.Icon != null;
            }
        }

        public void BindEmpty()
        {
            if (this.titleText != null)
            {
                this.titleText.text = "(none)";
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = string.Empty;
            }

            if (this.sourceText != null)
            {
                this.sourceText.text = string.Empty;
            }

            if (this.iconImage != null)
            {
                this.iconImage.sprite = null;
                this.iconImage.enabled = false;
            }
        }

        private static string FormatSource(RunChoiceSource source)
        {
            return source switch
            {
                RunChoiceSource.Starter => "Starter",
                RunChoiceSource.Shop => "Shop",
                _ => "Offering",
            };
        }
    }
}
