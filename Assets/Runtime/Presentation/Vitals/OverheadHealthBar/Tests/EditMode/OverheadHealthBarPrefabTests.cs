using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class OverheadHealthBarPrefabTests
    {
        private const string HudPath = "Assets/Runtime/Content/UI/HUD/HUD.prefab";

        [Test]
        public void Hud_HostsOverheadBarsAfterTheBloodVignette()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);

            Assert.That(hud.transform.childCount, Is.GreaterThan(1));
            Assert.That(hud.transform.GetChild(0).name, Is.EqualTo("BloodVignette"));
            Assert.That(hud.transform.GetChild(1).name, Is.EqualTo("OverheadHealthBars"));
        }
    }
}
