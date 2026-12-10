using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ExperienceBarWidget = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar.ExperienceBar;
using XpOrbFlight = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar.XpOrbFlight;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.ExperienceBar
{
    public class XpOrbFlightPrefabTests
    {
        [Test]
        public void ExperienceBarPrefab_WiresTheOrbFlight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/UI/HUD/ExperienceBar/ExperienceBar.prefab");
            var flight = prefab.GetComponent<XpOrbFlight>();
            var bar = prefab.GetComponent<ExperienceBarWidget>();
            var wired = typeof(ExperienceBarWidget).GetField(
                "flight",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(flight, Is.Not.Null);
            Assert.That(wired.GetValue(bar), Is.SameAs(flight));
            Assert.That(flight.GetComponent<Canvas>(), Is.Not.Null);
            var service = typeof(ExperienceBarWidget).GetField(
                "playerService",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(service.GetValue(bar), Is.Not.Null);
        }
    }
}
