using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public sealed class PauseAudioSettingsView : MonoBehaviour, IPauseAudioSettingsView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private TMP_Text title;

        [SerializeField]
        private RectTransform card;

        [SerializeField]
        private Vector2 cardSize = new Vector2(560f, 440f);

        [SerializeField]
        private Slider masterSlider;

        [SerializeField]
        private Slider musicSlider;

        [SerializeField]
        private Slider ambienceSlider;

        [SerializeField]
        private Slider sfxSlider;

        [SerializeField]
        private TMP_Text masterReadout;

        [SerializeField]
        private TMP_Text musicReadout;

        [SerializeField]
        private TMP_Text ambienceReadout;

        [SerializeField]
        private TMP_Text sfxReadout;

        [SerializeField]
        private Button backButton;

        public event Action<float> MasterChanged;

        public event Action<float> MusicChanged;

        public event Action<float> AmbienceChanged;

        public event Action<float> SfxChanged;

        public event Action BackClicked;

        private bool listening;

        private void OnEnable()
        {
            this.Listen();
        }

        private void OnDisable()
        {
            this.StopListening();
        }

        public void Show(float master, float music, float ambience, float sfx)
        {
            this.Listen();
            this.SetSlider(this.masterSlider, this.masterReadout, master);
            this.SetSlider(this.musicSlider, this.musicReadout, music);
            this.SetSlider(this.ambienceSlider, this.ambienceReadout, ambience);
            this.SetSlider(this.sfxSlider, this.sfxReadout, sfx);
            this.SetInteractable(true);

            if (this.title != null)
            {
                this.title.text = "Settings";
            }

            if (this.card != null)
            {
                this.card.sizeDelta = this.cardSize;
            }

            if (this.root != null)
            {
                this.root.SetActive(true);
            }

            this.WireNavigation();
            UIScreenFocus.SelectFirst(this.root != null ? this.root.transform : this.transform);
        }

        public void Hide()
        {
            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        public void SetInteractable(bool interactable)
        {
            SetSliderInteractable(this.masterSlider, interactable);
            SetSliderInteractable(this.musicSlider, interactable);
            SetSliderInteractable(this.ambienceSlider, interactable);
            SetSliderInteractable(this.sfxSlider, interactable);

            if (this.backButton != null)
            {
                this.backButton.interactable = interactable;
            }
        }

        private void WireNavigation()
        {
            Link(this.masterSlider, null, this.musicSlider);
            Link(this.musicSlider, this.masterSlider, this.ambienceSlider);
            Link(this.ambienceSlider, this.musicSlider, this.sfxSlider);
            Link(this.sfxSlider, this.ambienceSlider, this.backButton);
            Link(this.backButton, this.sfxSlider, null);
        }

        private void SetSlider(Slider slider, TMP_Text readout, float linear01)
        {
            var value = Mathf.Clamp01(linear01);
            if (slider != null)
            {
                slider.SetValueWithoutNotify(value);
            }

            SetReadout(readout, value);
        }

        private void OnMasterChanged(float value)
        {
            SetReadout(this.masterReadout, value);
            this.MasterChanged?.Invoke(value);
        }

        private void OnMusicChanged(float value)
        {
            SetReadout(this.musicReadout, value);
            this.MusicChanged?.Invoke(value);
        }

        private void OnAmbienceChanged(float value)
        {
            SetReadout(this.ambienceReadout, value);
            this.AmbienceChanged?.Invoke(value);
        }

        private void OnSfxChanged(float value)
        {
            SetReadout(this.sfxReadout, value);
            this.SfxChanged?.Invoke(value);
        }

        private void OnBackClicked()
        {
            this.BackClicked?.Invoke();
        }

        private void Listen()
        {
            if (this.listening || this.masterSlider == null)
            {
                return;
            }

            Bind(this.masterSlider, this.OnMasterChanged);
            Bind(this.musicSlider, this.OnMusicChanged);
            Bind(this.ambienceSlider, this.OnAmbienceChanged);
            Bind(this.sfxSlider, this.OnSfxChanged);

            if (this.backButton != null)
            {
                this.backButton.onClick.AddListener(this.OnBackClicked);
            }

            this.listening = true;
        }

        private void StopListening()
        {
            if (!this.listening)
            {
                return;
            }

            Unbind(this.masterSlider, this.OnMasterChanged);
            Unbind(this.musicSlider, this.OnMusicChanged);
            Unbind(this.ambienceSlider, this.OnAmbienceChanged);
            Unbind(this.sfxSlider, this.OnSfxChanged);

            if (this.backButton != null)
            {
                this.backButton.onClick.RemoveListener(this.OnBackClicked);
            }

            this.listening = false;
        }

        private static void Bind(Slider slider, UnityAction<float> handler)
        {
            if (slider != null)
            {
                slider.onValueChanged.AddListener(handler);
            }
        }

        private static void Unbind(Slider slider, UnityAction<float> handler)
        {
            if (slider != null)
            {
                slider.onValueChanged.RemoveListener(handler);
            }
        }

        private static void SetSliderInteractable(Slider slider, bool interactable)
        {
            if (slider != null)
            {
                slider.interactable = interactable;
            }
        }

        private static void SetReadout(TMP_Text readout, float linear01)
        {
            if (readout == null)
            {
                return;
            }

            var percent = Mathf.RoundToInt(Mathf.Clamp01(linear01) * 100f);
            readout.text = percent + "%";
        }

        private static void Link(Selectable selectable, Selectable up, Selectable down)
        {
            if (selectable == null)
            {
                return;
            }

            selectable.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
            };
        }
    }
}
