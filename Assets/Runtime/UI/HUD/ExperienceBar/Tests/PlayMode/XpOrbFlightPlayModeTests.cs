using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.UI.HUD.ExperienceBar
{
    public class XpOrbFlightPlayModeTests
    {
        [UnityTest]
        public IEnumerator OnScreenKill_ShowsAHudOrbAfterTheHop()
        {
            GameObject cameraObject = null;
            if (Camera.main == null)
            {
                cameraObject = new GameObject("XpOrbTestCamera");
                cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 2f, -12f), Quaternion.identity);
            }

            var canvasObject = new GameObject("XpOrbTestCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            canvasRect.pivot = new Vector2(0.5f, 0.5f);

            var bar = new GameObject("ExperienceBar", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            bar.transform.SetParent(canvasObject.transform, false);
            bar.GetComponent<Canvas>().overrideSorting = false;
            var fillObject = new GameObject("FillImage", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(bar.transform, false);
            var fill = fillObject.GetComponent<Image>();
            fill.color = new Color(0.91f, 0.69f, 0.24f, 1f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            var flight = bar.AddComponent<XpOrbFlight>();

            yield return null;
            Canvas.ForceUpdateCanvases();

            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            var origin = camera.transform.position + (camera.transform.forward * 8f);
            var launched = flight.TryLaunch(origin, 1, 1f, () => { }, () => { });

            Assert.That(launched, Is.True, "On-screen kill did not start an orb flight.");
            Assert.That(GameObject.Find("Motes"), Is.Not.Null);

            yield return new WaitForSeconds(0.35f);

            var orb = GameObject.Find("XpOrb");
            Assert.That(orb, Is.Not.Null);
            Assert.That(orb.activeInHierarchy, Is.True);
            var image = orb.GetComponent<Image>();
            Assert.That(image.sprite, Is.Not.Null);
            Assert.That(image.color.a, Is.GreaterThan(0.9f));
            Assert.That(image.rectTransform.rect.width, Is.GreaterThan(8f));

            Object.Destroy(canvasObject);
            Object.Destroy(cameraObject);
        }
    }
}
