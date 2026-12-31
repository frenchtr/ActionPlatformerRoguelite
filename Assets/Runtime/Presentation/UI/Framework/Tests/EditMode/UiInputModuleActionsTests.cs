using System.IO;
using NUnit.Framework;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    /// <summary>
    /// APR-77: UIRoot InputSystemUIInputModule must use project InputSystem_Actions.
    /// </summary>
    public class UiInputModuleActionsTests
    {
        private const string UiRootPrefabPath = "Assets/Runtime/Content/UI/UIRoot.prefab";
        private const string ProjectActionsGuid = "052faaac586de48259a63d0c4782560b";
        private const string TemplateActionsGuid = "ca9f5fa95ffab41fb9a615ab714db018";

        [Test]
        public void UIRoot_InputSystemUIInputModule_UsesProjectInputSystemActions()
        {
            var yaml = File.ReadAllText(UiRootPrefabPath);

            Assert.That(
                yaml.Contains($"guid: {ProjectActionsGuid}"),
                Is.True,
                "UIRoot InputSystemUIInputModule must reference InputSystem_Actions.");
            Assert.That(
                yaml.Contains($"guid: {TemplateActionsGuid}"),
                Is.False,
                "UIRoot must not reference the missing Unity template InputActions GUID.");
        }
    }
}
