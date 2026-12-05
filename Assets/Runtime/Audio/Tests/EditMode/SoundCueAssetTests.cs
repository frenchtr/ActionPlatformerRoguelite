using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio.Tests.EditMode
{
    public class SoundCueAssetTests
    {
        [TestCase("Assets/Runtime/Audio/Cues/Player Swing.asset")]
        [TestCase("Assets/Runtime/Audio/Cues/Hit Confirm.asset")]
        [TestCase("Assets/Runtime/Audio/Cues/Dungeon Bed.asset")]
        [TestCase("Assets/Runtime/Audio/Cues/Footstep.asset")]
        public void AuthoredCue_HasBoundAudioResource(string path)
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
            Assert.IsNotNull(cue, path);
            Assert.IsNotNull(cue.Resource, $"{path} resource is null — re-run Tools/Audio/Rebind SoundCue Resources");
            Assert.Greater(cue.VoiceCap, 0);
        }
    }
}
