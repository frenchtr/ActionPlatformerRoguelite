using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.DeathMark;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class DeathMarkIndicatorPrefabTests
    {
        private const string HudPath = "Assets/Runtime/Content/UI/HUD/HUD.prefab";
        private const string PrefabPath = "Assets/Runtime/Content/Boons/DeathMark/DeathMarkIndicator.prefab";

        [Test]
        public void Prefab_HasTheIndicatorAndAMark()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<DeathMarkIndicator>(), Is.Not.Null);
            Assert.That(prefab.transform.Find("Mark"), Is.Not.Null);
            Assert.That(
                new SerializedObject(prefab.GetComponent<DeathMarkIndicator>())
                    .FindProperty("playerService").objectReferenceValue,
                Is.Not.Null);
        }

        [Test]
        public void Hud_HostsTheDeathMarkIndicatorAfterOverheadBars()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            Assert.That(hud.transform.childCount, Is.GreaterThan(2));
            Assert.That(hud.transform.GetChild(1).name, Is.EqualTo("OverheadHealthBars"));
            Assert.That(hud.transform.GetChild(2).name, Is.EqualTo("DeathMarkIndicator"));
        }
    }
}
