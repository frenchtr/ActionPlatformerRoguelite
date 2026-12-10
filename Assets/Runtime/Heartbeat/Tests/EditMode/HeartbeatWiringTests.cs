using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Heartbeat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BloodVignette;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HeartbeatWiringTests
    {
        private const string ApplicationPath = "Assets/Runtime/Application/Resources/Application.prefab";

        private const string VignettePath = "Assets/Runtime/UI/HUD/BloodVignette/BloodVignette.prefab";

        [Test]
        public void Application_RunsTheClockAndTheClipPlayer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ApplicationPath);
            var driver = prefab.GetComponent<HeartbeatDriver>();
            var sfx = prefab.GetComponent<HeartbeatSfx>();

            Assert.That(driver, Is.Not.Null);
            Assert.That(sfx, Is.Not.Null);

            var driverObject = new SerializedObject(driver);
            Assert.That(driverObject.FindProperty("signalBus").objectReferenceValue, Is.Not.Null);
            Assert.That(driverObject.FindProperty("playerService").objectReferenceValue, Is.Not.Null);
            Assert.That(Evaluate(driverObject, "volumeByHealth", 0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Evaluate(driverObject, "volumeByHealth", 0.5f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Evaluate(driverObject, "inToOutSecondsByHealth", 0f), Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(Evaluate(driverObject, "restSecondsByHealth", 0f), Is.EqualTo(0.24f).Within(0.0001f));

            var sfxObject = new SerializedObject(sfx);
            var inCue = sfxObject.FindProperty("heartbeatIn").objectReferenceValue as SoundCue;
            var outCue = sfxObject.FindProperty("heartbeatOut").objectReferenceValue as SoundCue;
            Assert.That(inCue, Is.Not.Null);
            Assert.That(outCue, Is.Not.Null);
            Assert.That(inCue, Is.Not.SameAs(outCue));
            Assert.That(sfxObject.FindProperty("audioService").objectReferenceValue, Is.Not.Null);
            Assert.That(sfxObject.FindProperty("signalBus").objectReferenceValue, Is.SameAs(
                driverObject.FindProperty("signalBus").objectReferenceValue));
        }

        [Test]
        public void Vignette_AuthoredASmallPulseAboveTheHealthCurve()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VignettePath);
            var view = prefab.GetComponent<BloodVignetteView>();
            var strength = new SerializedObject(view).FindProperty("pulseStrength").floatValue;

            Assert.That(strength, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(BloodVignetteView.DisplayAlpha(0.5f, strength, 1f), Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(BloodVignetteView.DisplayAlpha(0.5f, strength, 0f), Is.EqualTo(0.5f).Within(0.0001f));
        }

        private static float Evaluate(SerializedObject owner, string property, float health)
        {
            var curve = owner.FindProperty(property).animationCurveValue;
            return curve.Evaluate(health);
        }
    }
}
