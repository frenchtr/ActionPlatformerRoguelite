#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.UI.Screens.Offering
{
    public class OfferingMenuPlayModeTests
    {
        private const string PrefabPath = "Assets/Runtime/UI/Screens/Offering/OfferingMenu.prefab";

        private GameObject canvasGo;
        private OfferingMenuView view;
        private CanvasGroup panelGroup;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            this.previousTimeScale = Time.timeScale;
            this.canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var instance = Object.Instantiate(prefab, this.canvasGo.transform);
            this.view = instance.GetComponent<OfferingMenuView>();
            Assert.That(this.view, Is.Not.Null);

            var panel = instance.transform.Find("Panel");
            Assert.That(panel, Is.Not.Null);
            this.panelGroup = panel.GetComponent<CanvasGroup>();
            Assert.That(this.panelGroup, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = this.previousTimeScale;
            Object.Destroy(this.canvasGo);
        }

        [UnityTest]
        public IEnumerator Show_KeepsChoicesLocked_UntilEntranceCompletes_WhenPaused()
        {
            Time.timeScale = 0f;
            yield return null;

            this.view.Show(CreatePresentations(3));

            Assert.That(this.view.IsVisible, Is.True);
            Assert.That(this.view.AreChoicesInteractable, Is.False);
            Assert.That(this.panelGroup.interactable, Is.False);
            Assert.That(this.panelGroup.blocksRaycasts, Is.True);
            Assert.That(this.panelGroup.alpha, Is.LessThan(1f));

            yield return new WaitForSecondsRealtime(0.12f);
            Assert.That(this.view.AreChoicesInteractable, Is.False, "choices must stay locked mid-entrance");
            Assert.That(this.panelGroup.alpha, Is.InRange(0.01f, 0.99f));

            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(this.panelGroup.alpha, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.panelGroup.interactable, Is.True);
            Assert.That(this.view.AreChoicesInteractable, Is.True);
            // Regression: Sequence must share useUnscaledTime with child tweens or PrimeTween
            // logs an error and the paused entrance never completes.
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_DuringEntrance_LeavesChoicesLocked()
        {
            Time.timeScale = 0f;
            yield return null;

            this.view.Show(CreatePresentations(3));
            Assert.That(this.view.AreChoicesInteractable, Is.False);
            Assert.That(this.panelGroup.alpha, Is.LessThan(1f));

            // One realtime frame is enough to be "during" the intro without racing completion.
            yield return new WaitForSecondsRealtime(0.02f);
            Assert.That(this.view.AreChoicesInteractable, Is.False, "must still be mid-entrance before hide");
            Assert.That(this.panelGroup.alpha, Is.LessThan(1f));

            this.view.Hide();

            Assert.That(this.view.IsVisible, Is.False);
            Assert.That(this.view.AreChoicesInteractable, Is.False);

            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(this.view.AreChoicesInteractable, Is.False, "stopped entrance must not unlock after hide");
        }

        private static OfferingPresentation[] CreatePresentations(int count)
        {
            var presentations = new OfferingPresentation[count];
            for (var i = 0; i < count; i++)
            {
                presentations[i] = new OfferingPresentation
                {
                    Title = $"Choice {i}",
                    Description = $"Desc {i}",
                };
            }

            return presentations;
        }
    }
}
#endif
