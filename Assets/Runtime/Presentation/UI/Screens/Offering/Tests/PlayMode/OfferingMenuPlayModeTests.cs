#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Offering;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.UI.Screens.Offering
{
    public class OfferingMenuPlayModeTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/UI/Screens/Offering/OfferingMenu.prefab";

        private const string TimeServicePath = "Assets/Runtime/Content/Time/Time Service.asset";

        private GameObject canvasGo;
        private OfferingMenuView view;
        private CanvasGroup panelGroup;
        private ITimeScope pauseScope;

        [SetUp]
        public void SetUp()
        {
            var timeService = AssetDatabase.LoadAssetAtPath<ScriptableTimeService>(TimeServicePath);
            Assert.That(timeService, Is.Not.Null);
            timeService.Initialize();
            this.pauseScope = timeService.Gameplay.CreateScope(0f);
            this.canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(AudioListener));
            var canvas = this.canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var canvasRect = this.canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);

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
            this.pauseScope?.Dispose();
            this.pauseScope = null;
            Object.Destroy(this.canvasGo);
        }

        [UnityTest]
        public IEnumerator Show_KeepsChoicesLocked_UntilEntranceCompletes_WhenPaused()
        {
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            yield return null;

            this.view.Show(CreatePresentations(3));

            var card = this.view.transform.Find("Panel/Window/Cards/Card0") as RectTransform;
            Assert.That(card, Is.Not.Null);
            Assert.That(card.rect.width, Is.GreaterThan(150f), "cards must be laid out before the fade is visible");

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
            Assert.That(Time.timeScale, Is.EqualTo(0f));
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
