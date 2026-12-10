using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ExperienceBarWidget = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar.ExperienceBar;
using PlayerAvatar = TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.PlayerCharacter;
using PlayerService = TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.ScriptablePlayerService;
using XpOrbFlight = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar.XpOrbFlight;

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

        [UnityTest]
        public IEnumerator Kill_WithOnlyThePlayerService_ShowsAnOrb()
        {
            GameObject cameraObject = null;
            if (Camera.main == null)
            {
                cameraObject = new GameObject("XpOrbTestCamera");
                cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 2f, -12f), Quaternion.identity);
            }

            var service = ScriptableObject.CreateInstance<PlayerService>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var player = new GameObject("XpOrbTestPlayer");
            player.SetActive(false);
            var health = player.AddComponent<HealthBehaviour>();
            var experience = player.AddComponent<ExperienceBehaviour>();
            var character = player.AddComponent<PlayerAvatar>();
            Set(health, "signalBus", bus);
            Set(experience, "signalBus", bus);
            Set(character, "playerService", service);
            Set(character, "health", health);
            player.SetActive(true);

            var canvasObject = new GameObject("XpOrbTestCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/UI/HUD/ExperienceBar/ExperienceBar.prefab");
            var bar = Object.Instantiate(prefab, canvasObject.transform);
            var barBehaviour = bar.GetComponent<ExperienceBarWidget>();
            Set(barBehaviour, "playerService", service);
            Set(barBehaviour, "signalBus", bus);
            Set(barBehaviour, "entity", null);

            yield return null;

            var camera = Camera.main;
            var origin = camera.transform.position + (camera.transform.forward * 8f);
            var enemy = new GameObject("XpOrbTestEnemy");
            enemy.SetActive(false);
            enemy.transform.position = origin;
            var enemyHealth = enemy.AddComponent<HealthBehaviour>();
            var reward = enemy.AddComponent<ExperienceRewardBehaviour>();
            Set(enemyHealth, "signalBus", bus);
            Set(enemyHealth, "baseMaximum", 10f);
            Set(reward, "signalBus", bus);
            Set(reward, "amount", 25f);
            enemy.SetActive(true);

            var hit = player.AddComponent<TestHit>();
            enemyHealth.Health.TakeDamage(hit, 100f, null);

            yield return new WaitForSeconds(0.35f);

            var orb = GameObject.Find("XpOrb");
            Assert.That(orb, Is.Not.Null);
            Assert.That(orb.activeInHierarchy, Is.True);
            Assert.That(orb.GetComponent<Image>().sprite, Is.Not.Null);

            Object.Destroy(bar);
            Object.Destroy(canvasObject);
            Object.Destroy(enemy);
            Object.Destroy(player);
            Object.Destroy(cameraObject);
            Object.DestroyImmediate(service);
            Object.DestroyImmediate(bus);
        }

        private static void Set(Object target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private sealed class TestHit : MonoBehaviour, IDamageSource
        {
        }
    }
}
