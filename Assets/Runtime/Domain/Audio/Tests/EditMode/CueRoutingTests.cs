using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class CueRoutingTests
    {
        private static readonly Dictionary<string, AudioBus> ExpectedBus = new()
        {
            ["Hit Confirm"] = AudioBus.SfxImpact,
            ["Player Hurt"] = AudioBus.SfxImpact,
            ["Player Death"] = AudioBus.SfxImpact,
            ["Enemy Death"] = AudioBus.SfxImpact,
            ["Impact Slash"] = AudioBus.SfxImpact,
            ["Impact Charge"] = AudioBus.SfxImpact,
            ["Impact Slam"] = AudioBus.SfxImpact,
            ["Impact Beam"] = AudioBus.SfxImpact,
            ["Impact Warp"] = AudioBus.SfxImpact,
            ["Player Parry"] = AudioBus.SfxImpact,
            ["Player Block"] = AudioBus.SfxImpact,
            ["Player Timed Block"] = AudioBus.SfxImpact,
            ["Player Riposte"] = AudioBus.SfxImpact,
            ["Ability Cast"] = AudioBus.SfxImpact,
            ["Player Swing"] = AudioBus.SfxWhoosh,
            ["Player Dash Swing"] = AudioBus.SfxWhoosh,
            ["Player Dash"] = AudioBus.SfxWhoosh,
            ["Enemy Telegraph"] = AudioBus.SfxWhoosh,
            ["Footstep"] = AudioBus.SfxFoley,
            ["Player Jump"] = AudioBus.SfxFoley,
            ["Player Wall Jump"] = AudioBus.SfxFoley,
            ["Player Land"] = AudioBus.SfxFoley,
            ["Door Open"] = AudioBus.SfxFoley,
            ["Door Close"] = AudioBus.SfxFoley,
            ["Heal"] = AudioBus.SfxFoley,
            ["Heartbeat In"] = AudioBus.SfxFoley,
            ["Heartbeat Out"] = AudioBus.SfxFoley,
        };

        [Test]
        public void ShippedCues_UseTheAuthoredFamilyBus()
        {
            foreach (var pair in ExpectedBus)
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>($"Assets/Runtime/Content/Audio/Cues/{pair.Key}.asset");
                Assert.IsNotNull(cue, pair.Key);
                Assert.AreEqual(pair.Value, cue.Bus, pair.Key);
            }
        }
    }
}
