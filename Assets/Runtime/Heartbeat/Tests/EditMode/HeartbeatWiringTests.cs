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

            var inToOutSeconds = driverObject.FindProperty("inToOutSeconds").floatValue;
            var restSeconds = driverObject.FindProperty("restSeconds").floatValue;
            Assert.That(inToOutSeconds, Is.EqualTo(HeartbeatCurves.DefaultInToOutSeconds).Within(0.0001f));
            Assert.That(restSeconds, Is.EqualTo(HeartbeatCurves.DefaultRestSeconds).Within(0.0001f));
            Assert.That(Evaluate(driverObject, "inToOutByHealth", 1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Evaluate(driverObject, "restByHealth", 1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(
                    driverObject.FindProperty("inToOutByHealth").animationCurveValue,
                    0f,
                    inToOutSeconds,
                    1f),
                Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(
                    driverObject.FindProperty("restByHealth").animationCurveValue,
                    0f,
                    restSeconds,
                    1f),
                Is.EqualTo(0.24f).Within(0.0001f));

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
        public void Vignette_ReachesTheHealthCurveOnIn_AndDropsByTheConfiguredAmountOnOut()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VignettePath);
            var view = prefab.GetComponent<BloodVignetteView>();
            var serialized = new SerializedObject(view);
            var curve = serialized.FindProperty("alphaByHealth").animationCurveValue;
            var fade = serialized.FindProperty("outFadeAmount").floatValue;
            var peak = BloodVignetteView.OpacityFor(0f, curve);

            Assert.That(peak, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(BloodVignetteView.OpacityFor(1f, curve), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(BloodVignetteView.DisplayAlpha(peak, 1f, fade), Is.EqualTo(peak).Within(0.0001f));
            Assert.That(
                BloodVignetteView.DisplayAlpha(peak, 0f, fade),
                Is.EqualTo(Mathf.Max(0f, peak - fade)).Within(0.0001f));
        }

        private static float Evaluate(SerializedObject owner, string property, float health)
        {
            var curve = owner.FindProperty(property).animationCurveValue;
            return curve.Evaluate(health);
        }
    }
}
