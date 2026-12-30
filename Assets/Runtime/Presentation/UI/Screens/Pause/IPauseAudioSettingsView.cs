using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public interface IPauseAudioSettingsView
    {
        event Action<float> MasterChanged;

        event Action<float> MusicChanged;

        event Action<float> AmbienceChanged;

        event Action<float> SfxChanged;

        event Action BackClicked;

        void Show(float master, float music, float ambience, float sfx);

        void Hide();

        void SetInteractable(bool interactable);
    }
}
