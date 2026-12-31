using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs
{
    /// <summary>
    /// Who is speaking. A beat references one of these, and the dialog shows the name and role
    /// apart from the spoken line.
    /// </summary>
    [CreateAssetMenu(fileName = "Speaker", menuName = "Action Platformer/Dialog/Speaker")]
    public sealed class Speaker : ScriptableObject
    {
        [SerializeField]
        private string displayName;

        [SerializeField]
        [Tooltip("Short subtitle under the name. Leave empty to hide it.")]
        private string role;

        public string DisplayName =>
            string.IsNullOrWhiteSpace(this.displayName) ? this.name : this.displayName.Trim();

        public string Role => string.IsNullOrWhiteSpace(this.role) ? string.Empty : this.role.Trim();
    }
}
