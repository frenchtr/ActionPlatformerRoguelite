using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public class PauseAudioSettingsPresenterTests
    {
        [Test]
        public void Present_ShowsTheStoredLevels()
        {
            var view = new FakeView();
            var store = new MemoryStore(new PlayerAudioSettings(0.1f, 0.2f, 0.3f, 0.4f));
            using var presenter = new PauseAudioSettingsPresenter(view, audio: null, store, () => { });
            presenter.Initialize();

            presenter.Present();

            Assert.That(presenter.IsOpen, Is.True);
            Assert.That(view.Shown, Is.EqualTo((0.1f, 0.2f, 0.3f, 0.4f)));
        }

        [Test]
        public void Change_SavesAndSetsThatBus()
        {
            var view = new FakeView();
            var store = new MemoryStore(PlayerAudioSettings.Full);
            var audio = new RecordingAudio();
            using var presenter = new PauseAudioSettingsPresenter(view, audio, store, () => { });
            presenter.Initialize();
            presenter.Present();

            view.RaiseMaster(0.35f);

            Assert.That(store.Saved.Master, Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(store.Saved.Music, Is.EqualTo(1f));
            Assert.That(audio.Volumes, Is.EqualTo(new[] { (AudioBus.Master, 0.35f) }));
        }

        [Test]
        public void Back_InvokesTheCallbackWithoutClosingItself()
        {
            var view = new FakeView();
            var backed = false;
            using var presenter = new PauseAudioSettingsPresenter(view, audio: null, new MemoryStore(PlayerAudioSettings.Full), () => backed = true);
            presenter.Initialize();
            presenter.Present();

            view.ClickBack();

            Assert.That(backed, Is.True);
            Assert.That(presenter.IsOpen, Is.True);
        }

        private sealed class MemoryStore : IPlayerAudioSettingsStore
        {
            private PlayerAudioSettings current;

            public MemoryStore(PlayerAudioSettings current)
            {
                this.current = current;
            }

            public PlayerAudioSettings Saved => this.current;

            public PlayerAudioSettings Load()
            {
                return this.current;
            }

            public void Save(PlayerAudioSettings settings)
            {
                this.current = settings;
            }
        }

        private sealed class RecordingAudio : IAudioService
        {
            public List<(AudioBus Bus, float Volume)> Volumes { get; } = new();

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

        private sealed class FakeView : IPauseAudioSettingsView
        {
            public (float Master, float Music, float Ambience, float Sfx) Shown { get; private set; }

            public int HideCalls { get; private set; }

            public event Action<float> MasterChanged;

            public event Action<float> MusicChanged;

            public event Action<float> AmbienceChanged;

            public event Action<float> SfxChanged;

            public event Action BackClicked;

            public void Show(float master, float music, float ambience, float sfx)
            {
                this.Shown = (master, music, ambience, sfx);
            }

            public void Hide()
            {
                this.HideCalls++;
            }

            public void SetInteractable(bool interactable)
            {
            }

            public void RaiseMaster(float value)
            {
                this.MasterChanged?.Invoke(value);
            }

            public void ClickBack()
            {
                this.BackClicked?.Invoke();
            }
        }
    }
}
