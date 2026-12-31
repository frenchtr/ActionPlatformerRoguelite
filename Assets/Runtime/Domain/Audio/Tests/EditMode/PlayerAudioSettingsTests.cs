using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class PlayerAudioSettingsTests
    {
        [Test]
        public void Full_IsEveryBusAtUnity()
        {
            var settings = PlayerAudioSettings.Full;

            Assert.That(settings.Master, Is.EqualTo(1f));
            Assert.That(settings.Music, Is.EqualTo(1f));
            Assert.That(settings.Ambience, Is.EqualTo(1f));
            Assert.That(settings.Sfx, Is.EqualTo(1f));
        }

        [Test]
        public void Constructor_ClampsAndTreatsNonFiniteAsFull()
        {
            var settings = new PlayerAudioSettings(2f, -0.25f, float.NaN, 0.4f);

            Assert.That(settings.Master, Is.EqualTo(1f));
            Assert.That(settings.Music, Is.EqualTo(0f));
            Assert.That(settings.Ambience, Is.EqualTo(1f));
            Assert.That(settings.Sfx, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void Apply_WritesOnlyTheFourPlayerBuses()
        {
            var audio = new RecordingAudio();
            var settings = new PlayerAudioSettings(0.2f, 0.4f, 0.6f, 0.8f);

            settings.Apply(audio);

            Assert.That(audio.Volumes, Is.EqualTo(new[]
            {
                (AudioBus.Master, 0.2f),
                (AudioBus.Music, 0.4f),
                (AudioBus.Ambience, 0.6f),
                (AudioBus.Sfx, 0.8f),
            }));
        }

        [Test]
        public void With_ReplacesOneBusAndKeepsTheOthers()
        {
            var settings = PlayerAudioSettings.Full.With(AudioBus.Music, 0.25f);

            Assert.That(settings.Music, Is.EqualTo(0.25f));
            Assert.That(settings.Master, Is.EqualTo(1f));
            Assert.That(settings.Sfx, Is.EqualTo(1f));
        }

        [Test]
        public void Get_RejectsBusesThatAreNotPlayerVolumes()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => PlayerAudioSettings.Full.Get(AudioBus.Ui));
        }

        private sealed class RecordingAudio : IAudioService
        {
            public System.Collections.Generic.List<(AudioBus Bus, float Volume)> Volumes { get; } = new();

            public void Play(SoundCue cue)
            {
            }

            public void Play(SoundCue cue, float volume)
            {
            }

            public void PlayAt(SoundCue cue, Vector3 worldPosition)
            {
            }

            public void Stop(SoundCue cue)
            {
            }

            public void Crossfade(SoundCue cue, float durationSeconds)
            {
            }

            public void TransitionTo(AudioSnapshotId snapshot)
            {
            }

            public void SetBusVolume(AudioBus bus, float linear01)
            {
                this.Volumes.Add((bus, linear01));
            }
        }
    }
}
