using System;
using System.Collections.Generic;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public class OfferingMenuView : MonoBehaviour, IOfferingMenuView
    {
        private static readonly Vector3 HiddenScale = new(0.94f, 0.94f, 1f);

        [SerializeField]
        private GameObject root;
        [SerializeField]
        private CanvasGroup canvasGroup;
        [SerializeField]
        private RectTransform content;
        [SerializeField]
        private OfferingCardView[] cards = Array.Empty<OfferingCardView>();
        [SerializeField]
        private TweenSettings showTweenSettings = new(0.3f, Ease.OutCubic, useUnscaledTime: true);
        [SerializeField]
        private float slideOffset = 28f;

        private Vector2 restPosition;
        private bool hasRestPosition;
        private Sequence entrance;
        private int activeChoiceCount;
        private bool choicesInteractable;
        private bool[] rerollAvailable = Array.Empty<bool>();

        public event Action<int> OfferingChosen;

        public event Action<int> RerollChosen;

        public bool IsVisible => this.root != null && this.root.activeSelf;

        public bool AreChoicesInteractable
        {
            get
            {
                if (this.activeChoiceCount <= 0 || this.cards.Length == 0)
                {
                    return false;
                }

                var card = this.cards[0];
                return card?.Button != null && card.Button.interactable;
            }
        }

        private void Awake()
        {
            for (var i = 0; i < this.cards.Length; i++)
            {
                var index = i;
                var card = this.cards[i];
                if (card?.Button == null)
                {
                    continue;
                }

                card.Button.onClick.AddListener(() => this.OfferingChosen?.Invoke(index));
                if (card.RerollButton != null)
                {
                    card.RerollButton.onClick.AddListener(() => this.RerollChosen?.Invoke(index));
                }
            }

            if (this.root == null)
            {
                this.root = this.gameObject;
            }

            if (this.canvasGroup == null && this.root != null)
            {
                this.canvasGroup = this.root.GetComponent<CanvasGroup>();
            }

            if (this.content != null)
            {
                this.CacheRestPosition();
            }
        }

        private void OnDestroy()
        {
            this.StopEntrance();
        }

        public void Show(IReadOnlyList<OfferingPresentation> offerings)
        {
            if (offerings == null)
            {
                throw new ArgumentNullException(nameof(offerings));
            }

            this.StopEntrance();
            this.choicesInteractable = false;
            this.rerollAvailable = Array.Empty<bool>();
            this.BindOfferings(offerings, interactable: false);
            this.ApplyRerollButtons();
            this.root.SetActive(true);

            if (!this.TryPlayEntrance())
            {
                this.SetChoicesInteractable(true);
            }
        }

        public void SetRerollAvailable(IReadOnlyList<bool> available)
        {
            if (available == null)
            {
                this.rerollAvailable = Array.Empty<bool>();
            }
            else
            {
                this.rerollAvailable = new bool[available.Count];
                for (var i = 0; i < available.Count; i++)
                {
                    this.rerollAvailable[i] = available[i];
                }
            }

            this.ApplyRerollButtons();
        }

        public void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable)
        {
            if (index < 0 || index >= this.cards.Length)
            {
                return;
            }

            var card = this.cards[index];
            card?.Bind(presentation);
            if (index < this.rerollAvailable.Length)
            {
                this.rerollAvailable[index] = rerollAvailable;
            }

            this.ApplyRerollButtons();
        }

        public void Hide()
        {
            this.StopEntrance();
            this.choicesInteractable = false;
            this.rerollAvailable = Array.Empty<bool>();
            this.SetChoicesInteractable(false);
            this.ApplyRerollButtons();
            this.ResetVisualState();

            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        private void BindOfferings(IReadOnlyList<OfferingPresentation> offerings, bool interactable)
        {
            this.activeChoiceCount = Mathf.Min(this.cards.Length, offerings.Count);

            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card == null)
                {
                    continue;
                }

                var hasOffering = i < offerings.Count;
                if (card.Button != null)
                {
                    card.Button.gameObject.SetActive(hasOffering);
                }

                if (!hasOffering)
                {
                    card.SetInteractable(false);
                    continue;
                }

                card.Bind(offerings[i]);
                card.SetInteractable(interactable);
            }
        }

        private bool TryPlayEntrance()
        {
            if (this.canvasGroup == null || this.content == null)
            {
                return false;
            }

            this.CacheRestPosition();
            this.ApplyHiddenPose();

            // Sequence owns useUnscaledTime for every grouped child; mismatch logs an error
            // and the children's setting is ignored, so a paused game never finishes the intro.
            this.entrance = Sequence.Create(useUnscaledTime: this.showTweenSettings.useUnscaledTime)
                .Group(Tween.Alpha(this.canvasGroup, 1f, this.showTweenSettings))
                .Group(Tween.UIAnchoredPosition(this.content, this.restPosition, this.showTweenSettings))
                .Group(Tween.Scale(this.content, Vector3.one, this.showTweenSettings))
                .OnComplete(this, static view => view.OnEntranceComplete());

            return true;
        }

        private void OnEntranceComplete()
        {
            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = 1f;
                this.canvasGroup.interactable = true;
                this.canvasGroup.blocksRaycasts = true;
            }

            if (this.content != null && this.hasRestPosition)
            {
                this.content.anchoredPosition = this.restPosition;
                this.content.localScale = Vector3.one;
            }

            this.SetChoicesInteractable(true);
        }

        private void ApplyRerollButtons()
        {
            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card == null)
                {
                    continue;
                }

                var available = i < this.activeChoiceCount
                    && i < this.rerollAvailable.Length
                    && this.rerollAvailable[i];
                card.SetRerollAvailable(available, this.choicesInteractable);
            }
        }

        private void SetChoicesInteractable(bool interactable)
        {
            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card == null)
                {
                    continue;
                }

                var shouldEnable = interactable && i < this.activeChoiceCount;
                card.SetInteractable(shouldEnable);
            }

            this.choicesInteractable = interactable && this.activeChoiceCount > 0;
            this.ApplyRerollButtons();

            if (this.canvasGroup != null)
            {
                this.canvasGroup.interactable = interactable && this.activeChoiceCount > 0;
            }

            if (interactable && this.activeChoiceCount > 0)
            {
                UIScreenFocus.SelectFirst(this);
            }
        }

        private void ApplyHiddenPose()
        {
            this.canvasGroup.alpha = 0f;
            this.canvasGroup.interactable = false;
            // Keep raycasts on so the dimmer still swallows combat clicks during the intro.
            this.canvasGroup.blocksRaycasts = true;
            this.content.anchoredPosition = this.restPosition + Vector2.up * this.slideOffset;
            this.content.localScale = HiddenScale;
        }

        private void ResetVisualState()
        {
            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = 1f;
                this.canvasGroup.interactable = false;
                this.canvasGroup.blocksRaycasts = false;
            }

            if (this.content != null && this.hasRestPosition)
            {
                this.content.anchoredPosition = this.restPosition;
                this.content.localScale = Vector3.one;
            }
        }

        private void CacheRestPosition()
        {
            if (this.content == null || this.hasRestPosition)
            {
                return;
            }

            this.restPosition = this.content.anchoredPosition;
            this.hasRestPosition = true;
        }

        private void StopEntrance()
        {
            this.entrance.Stop();
        }
    }
}
