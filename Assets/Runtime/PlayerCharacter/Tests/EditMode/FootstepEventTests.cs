using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.Tests.EditMode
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

        [TestCase("Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab")]
        [TestCase("Assets/Runtime/Enemy/MeleeEnemy.prefab")]
        [TestCase("Assets/Runtime/Enemy/RangedEnemy.prefab")]
        [TestCase("Assets/Runtime/Elite/Elite.prefab")]
        [TestCase("Assets/Runtime/Boss/Boss.prefab")]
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
