using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public sealed class PauseAudioSettingsPresenter : IDisposable
    {
        private readonly IPauseAudioSettingsView view;
        private readonly IAudioService audio;
        private readonly IPlayerAudioSettingsStore store;
        private readonly Action onBack;
        private PlayerAudioSettings settings = PlayerAudioSettings.Full;

        public PauseAudioSettingsPresenter(
            IPauseAudioSettingsView view,
            IAudioService audio,
            IPlayerAudioSettingsStore store,
            Action onBack)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.audio = audio;
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.onBack = onBack;
        }

        public bool IsOpen { get; private set; }

        public void Initialize()
        {
            this.view.MasterChanged += this.OnMasterChanged;
            this.view.MusicChanged += this.OnMusicChanged;
            this.view.AmbienceChanged += this.OnAmbienceChanged;
            this.view.SfxChanged += this.OnSfxChanged;
            this.view.BackClicked += this.OnBackClicked;
            this.Hide();
        }

        public void Dispose()
        {
            this.view.MasterChanged -= this.OnMasterChanged;
            this.view.MusicChanged -= this.OnMusicChanged;
            this.view.AmbienceChanged -= this.OnAmbienceChanged;
            this.view.SfxChanged -= this.OnSfxChanged;
            this.view.BackClicked -= this.OnBackClicked;
        }

        public void Present()
        {
            this.settings = this.store.Load() ?? PlayerAudioSettings.Full;
            this.IsOpen = true;
            this.view.Show(this.settings.Master, this.settings.Music, this.settings.Ambience, this.settings.Sfx);
        }

        public void Hide()
        {
            this.IsOpen = false;
            this.view.Hide();
        }

        private void OnMasterChanged(float value)
        {
            this.Commit(AudioBus.Master, value);
        }

        private void OnMusicChanged(float value)
        {
            this.Commit(AudioBus.Music, value);
        }

        private void OnAmbienceChanged(float value)
        {
            this.Commit(AudioBus.Ambience, value);
        }

        private void OnSfxChanged(float value)
        {
            this.Commit(AudioBus.Sfx, value);
        }

        private void OnBackClicked()
        {
            this.onBack?.Invoke();
        }

        private void Commit(AudioBus bus, float value)
        {
            this.settings = (this.settings ?? PlayerAudioSettings.Full).With(bus, value);
            this.store.Save(this.settings);
            this.audio?.SetBusVolume(bus, this.settings.Get(bus));
        }
    }
}
