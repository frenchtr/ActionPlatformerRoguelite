using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players.Tests.EditMode
{
    public class FootstepEventTests
    {
        [Test]
        public void FootEvents_PlayOneSpatialStepPerContact()
        {
            var clip = AudioClip.Create("Step", 4410, 1, 44100, false);
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            SetField(cue, "bus", AudioBus.Sfx);
            SetField(cue, "resource", (AudioResource)clip);
            SetField(cue, "voiceCap", 4);
            SetField(cue, "minInterval", 10f);

            var audio = ScriptableObject.CreateInstance<ScriptableAudioService>();
            var body = new GameObject("feet");
            body.transform.position = new Vector3(6f, 1f, 0f);
            try
            {
                var events = body.AddComponent<FootstepEvents>();
                events.Bind(audio, cue);

                events.FootL();
                events.FootR();

                var placed = CountSpatialSourcesNear(body.transform.position);
                Assert.AreEqual(1, placed, "A blend-tree double fire in one frame should be one step.");
            }
            finally
            {
                audio.Dispose();
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(cue);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void Awake_PutsTheReceiverOnTheAnimatorObject()
        {
            var root = new GameObject("character");
            var visual = new GameObject("mesh");
            visual.transform.SetParent(root.transform, false);
            var animator = visual.AddComponent<Animator>();
            var character = root.AddComponent<CharacterAnimator>();
            try
            {
                var serialized = new SerializedObject(character);
                serialized.FindProperty("animator").objectReferenceValue = animator;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                typeof(CharacterAnimator)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(character, null);

                Assert.IsNotNull(visual.GetComponent<FootstepEvents>());
                Assert.IsNull(root.GetComponent<FootstepEvents>());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void StrikeAndPlantEvents_DoNotPlayAStep()
        {
            var clip = AudioClip.Create("Step", 4410, 1, 44100, false);
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            SetField(cue, "bus", AudioBus.Sfx);
            SetField(cue, "resource", (AudioResource)clip);
            SetField(cue, "voiceCap", 4);
            SetField(cue, "minInterval", 10f);

            var audio = ScriptableObject.CreateInstance<ScriptableAudioService>();
            var body = new GameObject("events");
            body.transform.position = new Vector3(4f, 2f, 0f);
            try
            {
                var events = body.AddComponent<FootstepEvents>();
                events.Bind(audio, cue);

                events.Hit();
                events.Land();
                events.Shoot();
                events.WeaponSwitch();

                Assert.AreEqual(0, CountSpatialSourcesNear(body.transform.position));

                events.FootL();
                Assert.AreEqual(1, CountSpatialSourcesNear(body.transform.position));
            }
            finally
            {
                audio.Dispose();
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(cue);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void PlayedCharacterClips_HaveAParameterlessReceiver()
        {
            var clips = new HashSet<AnimationClip>();
            CollectControllerClips(PlayerAnimatorBuilder.ControllerPath, clips);
            CollectControllerClips("Assets/Runtime/Content/Enemies/MeleeEnemy.overrideController", clips);
            CollectControllerClips("Assets/Runtime/Content/Encounters/Elite/Elite.overrideController", clips);
            CollectControllerClips("Assets/Runtime/Content/Encounters/Boss/Boss.overrideController", clips);

            AddNamedClip(
                clips,
                "Assets/ThirdParty/ExplosiveLLC/Archer Warrior Mecanim Animation Pack/Animations/Archer@RangeAttack1.FBX",
                "RangeAttack1");
            AddNamedClip(
                clips,
                "Assets/ThirdParty/ExplosiveLLC/Archer Warrior Mecanim Animation Pack/Animations/Archer@RangeAttack1_Run.FBX",
                "RangeAttack1_Run");

            var receivers = ParameterlessReceivers();
            var seen = new HashSet<string>();
            foreach (var clip in clips)
            {
                if (clip == null)
                {
                    continue;
                }

                var events = clip.events;
                for (var i = 0; i < events.Length; i++)
                {
                    var name = events[i].functionName;
                    seen.Add(name);
                    Assert.IsTrue(
                        receivers.Contains(name),
                        $"{clip.name} fires '{name}' and FootstepEvents has no parameterless receiver.");
                }
            }

            Assert.IsTrue(seen.Contains("Hit"), "Attack clips should still carry a Hit event.");
            Assert.IsTrue(seen.Contains("Land"), "Dash clips should still carry a Land event.");
            Assert.IsTrue(seen.Contains("Shoot"), "Bow clips should still carry a Shoot event.");
            Assert.IsTrue(seen.Contains("FootL"), "Locomotion clips should still carry a FootL event.");
        }

        [TestCase("Assets/Runtime/Content/Players/PlayerCharacter.prefab")]
        [TestCase("Assets/Runtime/Content/Enemies/MeleeEnemy.prefab")]
        [TestCase("Assets/Runtime/Content/Enemies/RangedEnemy.prefab")]
        [TestCase("Assets/Runtime/Content/Encounters/Elite/Elite.prefab")]
        [TestCase("Assets/Runtime/Content/Encounters/Boss/Boss.prefab")]
        public void Character_UsesTheSharedFootstepCue(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            var behaviours = prefab.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                Assert.IsNotNull(behaviours[i], $"{path} has a missing script.");
            }

            var animator = prefab.GetComponent<CharacterAnimator>();
            Assert.IsNotNull(animator, path);
            var serialized = new SerializedObject(animator);
            Assert.IsNotNull(serialized.FindProperty("footstepAudio").objectReferenceValue, path);
            var cue = serialized.FindProperty("footstepCue").objectReferenceValue as SoundCue;
            Assert.IsNotNull(cue, path);
            Assert.AreEqual("Footstep", cue.name);
        }

        private static void CollectControllerClips(string path, HashSet<AnimationClip> clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            Assert.IsNotNull(controller, path);
            var listed = controller.animationClips;
            for (var i = 0; i < listed.Length; i++)
            {
                if (listed[i] != null)
                {
                    clips.Add(listed[i]);
                }
            }

            if (controller is not AnimatorOverrideController over)
            {
                return;
            }

            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            over.GetOverrides(pairs);
            for (var i = 0; i < pairs.Count; i++)
            {
                if (pairs[i].Value != null)
                {
                    clips.Add(pairs[i].Value);
                }
            }
        }

        private static void AddNamedClip(HashSet<AnimationClip> clips, string path, string clipName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && clip.name == clipName)
                {
                    clips.Add(clip);
                    return;
                }
            }

            Assert.Fail($"Missing clip {clipName} at {path}.");
        }

        private static HashSet<string> ParameterlessReceivers()
        {
            var receivers = new HashSet<string>();
            var methods = typeof(FootstepEvents).GetMethods(BindingFlags.Instance | BindingFlags.Public);
            for (var i = 0; i < methods.Length; i++)
            {
                if (methods[i].DeclaringType == typeof(FootstepEvents) && methods[i].GetParameters().Length == 0)
                {
                    receivers.Add(methods[i].Name);
                }
            }

            return receivers;
        }

        private static int CountSpatialSourcesNear(Vector3 position)
        {
            var sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude);
            var count = 0;
            for (var i = 0; i < sources.Length; i++)
            {
                if (sources[i].spatialBlend > 0.5f
                    && Vector3.Distance(sources[i].transform.position, position) < 0.05f)
                {
                    count++;
                }
            }

            return count;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }
    }
}
