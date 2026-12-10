using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves;
using RemainingWavesWidget = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves.RemainingWaves;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.RemainingWaves
{
    public class RemainingWavesPrefabTests
    {
        private const string PrefabPath = "Assets/Runtime/UI/HUD/RemainingWaves/RemainingWaves.prefab";
        private const string HudPath = "Assets/Runtime/UI/HUD/HUD.prefab";

        [Test]
        public void Prefab_ShowsCaptionAndFractionOnAFilledBarThatDoesNotRaycast()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var rect = prefab.GetComponent<RectTransform>();
            var caption = prefab.transform.Find("Caption").GetComponent<TMP_Text>();
            var fraction = prefab.transform.Find("Track/Fraction").GetComponent<TMP_Text>();
            var track = prefab.transform.Find("Track").GetComponent<Image>();
            var fill = prefab.transform.Find("Track/Fill").GetComponent<Image>();
            var group = prefab.GetComponent<CanvasGroup>();

            Assert.That(prefab.GetComponent<RemainingWavesWidget>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<RemainingWavesView>(), Is.Not.Null);
            Assert.That(caption.text, Is.EqualTo(RemainingWavesView.Caption));
            Assert.That(caption.horizontalAlignment, Is.EqualTo(HorizontalAlignmentOptions.Left));
            Assert.That(caption.fontSize, Is.EqualTo(UiTypeScale.Caption));
            Assert.That(fraction.fontSize, Is.EqualTo(UiTypeScale.Readout));
            Assert.That(caption.raycastTarget, Is.False);
            Assert.That(fraction.raycastTarget, Is.False);
            Assert.That(track.raycastTarget, Is.False);
            Assert.That(fill.raycastTarget, Is.False);
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));
            Assert.That(fill.fillAmount, Is.EqualTo(0f));
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.alpha, Is.EqualTo(0f));
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(rect.pivot, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-48f, -40f)));
        }

        [Test]
        public void Hud_HostsTheReadoutInTheUpperRight()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            var readout = hud.transform.Find("RemainingWaves").GetComponent<RectTransform>();

            Assert.That(readout, Is.Not.Null);
            Assert.That(readout.anchorMin, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(readout.anchorMax, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(readout.pivot, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(readout.anchoredPosition, Is.EqualTo(new Vector2(-48f, -40f)));
        }
    }
}
