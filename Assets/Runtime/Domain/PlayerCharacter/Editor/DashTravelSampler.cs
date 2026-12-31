using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter
{
    /// <summary>
    /// Reads the traveling dash clip's forward curve without playing that clip on the character.
    /// The curve is cumulative meters over normalized time.
    /// </summary>
    public static class DashTravelSampler
    {
        public static AnimationCurve Sample(AnimationClip clip)
        {
            if (clip == null || clip.length <= 0f)
            {
                return new AnimationCurve();
            }

            var fromCurves = FromBindings(clip);
            if (DashRootMotion.CurveEnd(fromCurves) > DashRootMotion.DeltaEpsilon)
            {
                return fromCurves;
            }

            return FromPlayback(clip);
        }

        private static AnimationCurve FromBindings(AnimationClip clip)
        {
            AnimationCurve best = null;
            var bestSpan = 0f;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            for (var i = 0; i < bindings.Length; i++)
            {
                var property = bindings[i].propertyName;
                if (property != "RootT.x"
                    && property != "RootT.z"
                    && property != "MotionT.x"
                    && property != "MotionT.z"
                    && property != "m_LocalPosition.x"
                    && property != "m_LocalPosition.z")
                {
                    continue;
                }

                var curve = AnimationUtility.GetEditorCurve(clip, bindings[i]);
                if (curve == null || curve.length == 0)
                {
                    continue;
                }

                var span = Mathf.Abs(curve.keys[curve.length - 1].value - curve.keys[0].value);
                if (span > bestSpan)
                {
                    bestSpan = span;
                    best = curve;
                }
            }

            if (best == null || clip.length <= 0f)
            {
                return new AnimationCurve();
            }

            return Normalize(clip.length, time =>
            {
                var value = best.Evaluate(time) - best.keys[0].value;
                return best.keys[best.length - 1].value >= best.keys[0].value ? value : -value;
            });
        }

        private static AnimationCurve FromPlayback(AnimationClip clip)
        {
            var avatar = FindAvatar(clip);
            if (avatar == null)
            {
                return new AnimationCurve();
            }

            var host = new GameObject("DashTravelSample")
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            var controllerPath = "Assets/Runtime/Content/PlayerCharacter/Editor/DashTravelSample.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            try
            {
                var layer = controller.layers[0];
                var state = layer.stateMachine.AddState("Dash");
                state.motion = clip;
                layer.stateMachine.defaultState = state;
                controller.layers = new[] { layer };

                var animator = host.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = true;
                animator.runtimeAnimatorController = controller;
                var capture = host.AddComponent<DashTravelCapture>();
                animator.Update(0f);

                var samples = new List<Vector3> { Vector3.zero };
                var cursor = Vector3.zero;
                var steps = Mathf.Max(8, Mathf.RoundToInt(clip.length * clip.frameRate));
                var step = clip.length / steps;
                for (var i = 0; i < steps; i++)
                {
                    capture.Delta = Vector3.zero;
                    var before = host.transform.position;
                    animator.Update(step);
                    var delta = capture.Delta.sqrMagnitude > 1e-10f
                        ? capture.Delta
                        : host.transform.position - before;
                    cursor += delta;
                    samples.Add(cursor);
                }

                var axis = DominantAxis(samples[samples.Count - 1]);
                if (Mathf.Abs(samples[samples.Count - 1][axis]) <= DashRootMotion.DeltaEpsilon)
                {
                    return new AnimationCurve();
                }

                return Normalize(clip.length, time =>
                {
                    var index = Mathf.Clamp(Mathf.RoundToInt(time / step), 0, samples.Count - 1);
                    return samples[index][axis];
                });
            }
            finally
            {
                Object.DestroyImmediate(host);
                AssetDatabase.DeleteAsset(controllerPath);
            }
        }

        private static AnimationCurve Normalize(float length, System.Func<float, float> valueAt)
        {
            var steps = Mathf.Max(8, Mathf.RoundToInt(length * 30f));
            var keys = new Keyframe[steps + 1];
            var end = valueAt(length);
            var sign = end < 0f ? -1f : 1f;
            for (var i = 0; i <= steps; i++)
            {
                var time = length * i / steps;
                keys[i] = new Keyframe(i / (float)steps, sign * valueAt(time));
            }

            var curve = new AnimationCurve(keys);
            for (var i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }

            return curve;
        }

        private static int DominantAxis(Vector3 travel)
        {
            var axis = 0;
            if (Mathf.Abs(travel.y) > Mathf.Abs(travel[axis]))
            {
                axis = 1;
            }

            if (Mathf.Abs(travel.z) > Mathf.Abs(travel[axis]))
            {
                axis = 2;
            }

            return axis;
        }

        private static Avatar FindAvatar(AnimationClip clip)
        {
            var path = AssetDatabase.GetAssetPath(clip);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Avatar avatar && avatar.isValid && avatar.isHuman)
                {
                    return avatar;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Holds one animator tick of root motion. The transform is left where it is,
    /// so a pitched root rotation cannot turn later samples.
    /// </summary>
    public sealed class DashTravelCapture : MonoBehaviour
    {
        public Vector3 Delta;

        private void OnAnimatorMove()
        {
            var animator = this.GetComponent<Animator>();
            if (animator != null)
            {
                this.Delta += animator.deltaPosition;
            }
        }
    }
}
