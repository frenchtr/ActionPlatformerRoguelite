using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public sealed class PauseMenuViewTests
    {
        [Test]
        public void Show_WithReturnHome_WiresResumeDownEvenWhenPanelWasInactive()
        {
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            var root = new GameObject("PauseRoot", typeof(RectTransform));
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            panel.SetActive(false);

            var resumeGo = new GameObject("Resume", typeof(RectTransform), typeof(Image), typeof(Button));
            resumeGo.transform.SetParent(panel.transform, false);
            var homeGo = new GameObject("ReturnHome", typeof(RectTransform), typeof(Image), typeof(Button));
            homeGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<PauseMenuView>();
            SetField(view, "root", panel);
            SetField(view, "resumeButton", resumeGo.GetComponent<Button>());
            SetField(view, "returnHomeButton", homeGo.GetComponent<Button>());

            view.Show(showReturnHome: true);

            var resume = resumeGo.GetComponent<Button>();
            var home = homeGo.GetComponent<Button>();
            Assert.That(panel.activeSelf, Is.True);
            Assert.That(home.gameObject.activeSelf, Is.True);
            Assert.That(resume.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
            Assert.That(resume.navigation.selectOnDown, Is.SameAs(home));
            Assert.That(home.navigation.selectOnUp, Is.SameAs(resume));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(eventSystemGo);
        }

        [Test]
        public void Show_WithoutReturnHome_DoesNotLinkDown()
        {
            var root = new GameObject("PauseRoot", typeof(RectTransform));
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);

            var resumeGo = new GameObject("Resume", typeof(RectTransform), typeof(Image), typeof(Button));
            resumeGo.transform.SetParent(panel.transform, false);
            var homeGo = new GameObject("ReturnHome", typeof(RectTransform), typeof(Image), typeof(Button));
            homeGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<PauseMenuView>();
            SetField(view, "root", panel);
            SetField(view, "resumeButton", resumeGo.GetComponent<Button>());
            SetField(view, "returnHomeButton", homeGo.GetComponent<Button>());

            view.Show(showReturnHome: false);

            Assert.That(homeGo.activeSelf, Is.False);
            Assert.That(resumeGo.GetComponent<Button>().navigation.selectOnDown, Is.Null);

            Object.DestroyImmediate(root);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(
                name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
