using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunSummary
{
    /// <summary>
    /// MonoBehaviour host for <see cref="RunChoiceRowView"/> so prefab instances can bind at runtime.
    /// </summary>
    public sealed class RunChoiceRowBinder : MonoBehaviour
    {
        [SerializeField]
        private RunChoiceRowView row = new();

        public void Bind(RunChoiceSummary choice)
        {
            this.row?.Bind(choice);
        }

        public void BindEmpty()
        {
            this.row?.BindEmpty();
        }
    }
}
