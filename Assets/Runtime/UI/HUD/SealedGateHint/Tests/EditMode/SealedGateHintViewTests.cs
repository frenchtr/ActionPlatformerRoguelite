using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.SealedGateHint;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.SealedGateHint
{
    public class SealedGateHintViewTests
    {
        [Test]
        public void Show_SetsClearTheRoomFirst_AndHideTurnsThePanelOff()
        {
            var root = new GameObject("SealedGateHint", typeof(RectTransform), typeof(SealedGateHintView));
            root.SetActive(false);
            try
            {
                var panel = new GameObject("Panel", typeof(RectTransform));
                panel.transform.SetParent(root.transform, false);
                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(panel.transform, false);
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                var view = root.GetComponent<SealedGateHintView>();
                Set(view, "root", panel);
                Set(view, "labelText", label);

                view.Show();

                Assert.That(label.text, Is.EqualTo(SealedGateHintView.Copy));
                Assert.That(SealedGateHintView.Copy, Is.EqualTo("Clear the room first"));
                Assert.That(label.color, Is.EqualTo(DialogChromePalette.Ink));
                Assert.That(panel.activeSelf, Is.True);

                view.Hide();

                Assert.That(panel.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Set(object target, string field, object value)
        {
            typeof(SealedGateHintView).GetField(
                field,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
