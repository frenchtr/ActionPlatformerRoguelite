using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary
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
