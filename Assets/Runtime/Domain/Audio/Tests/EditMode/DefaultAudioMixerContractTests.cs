using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class DefaultAudioMixerContractTests
    {
        [Test]
        public void OutputGroupNames_MatchAuthoredTrimGroups()
        {
            Assert.AreEqual("Music Trim", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.Music));
            Assert.AreEqual("Ambience Trim", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.Ambience));
            Assert.AreEqual("Stinger Trim", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.Stinger));
            Assert.AreEqual("SFX Trim", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.Sfx));
            Assert.AreEqual("Impacts", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.SfxImpact));
            Assert.AreEqual("Whooshes", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.SfxWhoosh));
            Assert.AreEqual("Foley", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.SfxFoley));
            Assert.AreEqual("UI Trim", DefaultAudioMixerContract.GetOutputGroupName(AudioBus.Ui));
        }

        [Test]
        public void VolumeParameterNames_MatchExposedMixerParameters()
        {
            Assert.AreEqual("MasterVolume", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Master));
            Assert.AreEqual("MusicTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Music));
            Assert.AreEqual("AmbienceTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Ambience));
            Assert.AreEqual("StingerTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Stinger));
            Assert.AreEqual("SFXTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Sfx));
            Assert.AreEqual("SFXTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.SfxImpact));
            Assert.AreEqual("SFXTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.SfxWhoosh));
            Assert.AreEqual("SFXTrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.SfxFoley));
            Assert.AreEqual("UITrim", DefaultAudioMixerContract.GetVolumeParameterName(AudioBus.Ui));
        }

        [Test]
        public void SnapshotNames_MatchAuthoredSnapshots()
        {
            Assert.AreEqual("Gameplay", DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.Gameplay));
            Assert.AreEqual("Paused", DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.Paused));
            Assert.AreEqual("Boss", DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.Boss));
            Assert.AreEqual("Run End", DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.RunEnd));
        }

        [Test]
        public void TransitionSeconds_MatchMixerAuthoringTargets()
        {
            Assert.AreEqual(0.2f, DefaultAudioMixerContract.GetTransitionSeconds(AudioSnapshotId.Gameplay, AudioSnapshotId.Paused));
            Assert.AreEqual(0.35f, DefaultAudioMixerContract.GetTransitionSeconds(AudioSnapshotId.Paused, AudioSnapshotId.Gameplay));
            Assert.AreEqual(1.0f, DefaultAudioMixerContract.GetTransitionSeconds(AudioSnapshotId.Gameplay, AudioSnapshotId.Boss));
            Assert.AreEqual(1.0f, DefaultAudioMixerContract.GetTransitionSeconds(AudioSnapshotId.Boss, AudioSnapshotId.Gameplay));
            Assert.AreEqual(0.4f, DefaultAudioMixerContract.GetTransitionSeconds(AudioSnapshotId.Gameplay, AudioSnapshotId.RunEnd));
        }
    }
}
