using System;
using System.Collections.Generic;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
        private InputActionAsset actions;

        [SerializeField]
        private Button backButton;

        private Sequence entrance;
        private int activeChoiceCount;
        private bool choicesInteractable;
        private bool backAvailable;
        private bool backBound;
        private bool[] rerollAvailable = Array.Empty<bool>();

        private InputActionAsset runtimeActions;
        private InputAction secondaryAction;

        public event Action<int> OfferingChosen;

        public event Action<int> RerollChosen;

        public event Action BackChosen;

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
        }

        private void OnDestroy()
        {
            this.UnbindBackButton();
            this.UnbindSecondary();
            this.StopEntrance();
        }

        private void OnBackClicked()
        {
            this.BackChosen?.Invoke();
        }

        private void Update()
        {
            if (!this.IsVisible
                || !this.choicesInteractable
                || this.secondaryAction == null
                || !this.secondaryAction.WasPressedThisFrame())
            {
                return;
            }

            this.TryRerollFocusedCard();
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
            this.BindSecondary();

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

        public void SetBackAvailable(bool available)
        {
            this.backAvailable = available;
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
            this.UnbindSecondary();
            this.backAvailable = false;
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

        /// <summary>
        /// Rerolls the focused offering card when Secondary (West / R) is pressed.
        /// </summary>
        public bool TryRerollFocusedCard()
        {
            if (!this.choicesInteractable)
            {
                return false;
            }

            var index = this.FindFocusedCardIndex();
            if (index < 0)
            {
                return false;
            }

            if (index >= this.rerollAvailable.Length || !this.rerollAvailable[index])
            {
                return false;
            }

            var reroll = this.cards[index]?.RerollButton;
            if (reroll == null || !reroll.gameObject.activeInHierarchy || !reroll.interactable)
            {
                return false;
            }

            this.RerollChosen?.Invoke(index);
            return true;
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

            // Layout the window while it is still invisible. The card groups place their
            // children on the canvas rebuild, and fading in before that shows them stacked.
            this.canvasGroup.alpha = 0f;
            this.canvasGroup.interactable = false;
            this.canvasGroup.blocksRaycasts = true;
            this.RebuildLayoutWhileHidden();
            this.content.localScale = HiddenScale;

            // Sequence owns useUnscaledTime for every grouped child; mismatch logs an error
            // and the children's setting is ignored, so a paused game never finishes the intro.
            // The card row's position belongs to the window layout group, so the entrance
            // only fades and scales.
            this.entrance = Sequence.Create(useUnscaledTime: this.showTweenSettings.useUnscaledTime)
                .Group(Tween.Alpha(this.canvasGroup, 1f, this.showTweenSettings))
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

            if (this.content != null)
            {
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

            this.ApplyBackButton();
            this.WireControllerNavigation();
        }

        private void ApplyBackButton()
        {
            if (this.backButton == null)
            {
                return;
            }

            if (this.backAvailable)
            {
                // Activate before subscribing. Button.Awake replaces onClick if a listener
                // was added while the object was still inactive.
                this.backButton.gameObject.SetActive(true);
                this.BindBackButton();
            }

            this.backButton.interactable = this.backAvailable && this.choicesInteractable;

            if (!this.backAvailable)
            {
                this.backButton.gameObject.SetActive(false);
            }
        }

        private void BindBackButton()
        {
            if (this.backBound || this.backButton == null)
            {
                return;
            }

            this.backButton.onClick.AddListener(this.OnBackClicked);
            this.backBound = true;
        }

        private void UnbindBackButton()
        {
            if (this.backBound && this.backButton != null)
            {
                this.backButton.onClick.RemoveListener(this.OnBackClicked);
            }

            this.backBound = false;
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

        private void WireControllerNavigation()
        {
            var back = this.IsBackNavigable() ? this.backButton : null;
            Button backTarget = null;

            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card?.Button == null || i >= this.activeChoiceCount)
                {
                    continue;
                }

                if (backTarget == null)
                {
                    backTarget = card.Button;
                }

                var left = i > 0 ? this.cards[i - 1]?.Button : null;
                var right = i < this.activeChoiceCount - 1 ? this.cards[i + 1]?.Button : null;
                var reroll = IsRerollNavigable(card) ? card.RerollButton : null;

                card.Button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = left,
                    selectOnRight = right,
                    selectOnDown = reroll != null ? reroll : back,
                };

                if (card.RerollButton == null)
                {
                    continue;
                }

                if (reroll == null)
                {
                    card.RerollButton.navigation = new Navigation { mode = Navigation.Mode.None };
                    continue;
                }

                var leftReroll = i > 0 && IsRerollNavigable(this.cards[i - 1])
                    ? this.cards[i - 1].RerollButton
                    : null;
                var rightReroll = i < this.activeChoiceCount - 1 && IsRerollNavigable(this.cards[i + 1])
                    ? this.cards[i + 1].RerollButton
                    : null;

                card.RerollButton.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = card.Button,
                    selectOnLeft = leftReroll,
                    selectOnRight = rightReroll,
                    selectOnDown = back,
                };
            }

            if (this.backButton == null)
            {
                return;
            }

            this.backButton.navigation = back != null && backTarget != null
                ? new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = backTarget,
                }
                : new Navigation { mode = Navigation.Mode.None };
        }

        private bool IsBackNavigable()
        {
            return this.backButton != null
                && this.backButton.gameObject.activeInHierarchy
                && this.backButton.interactable;
        }

        private static bool IsRerollNavigable(OfferingCardView card)
        {
            var reroll = card?.RerollButton;
            return reroll != null
                && reroll.gameObject.activeInHierarchy
                && reroll.interactable;
        }

        private int FindFocusedCardIndex()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (selected == null)
            {
                return -1;
            }

            for (var i = 0; i < this.activeChoiceCount && i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card?.Button != null && selected == card.Button.gameObject)
                {
                    return i;
                }

                if (card?.RerollButton != null && selected == card.RerollButton.gameObject)
                {
                    return i;
                }
            }

            return -1;
        }

        private void BindSecondary()
        {
            this.UnbindSecondary();

            if (this.actions == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Offering Secondary)";
            var map = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.secondaryAction = map?.FindAction("Secondary", throwIfNotFound: false);
            if (this.secondaryAction == null)
            {
                Debug.LogWarning(
                    "[OfferingMenuView] Missing UI/Secondary action; gamepad West / R will not reroll.",
                    this);
                this.UnbindSecondary();
                return;
            }

            this.secondaryAction.Enable();
        }

        private void UnbindSecondary()
        {
            if (this.secondaryAction != null)
            {
                this.secondaryAction.Disable();
                this.secondaryAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }

        private void RebuildLayoutWhileHidden()
        {
            if (this.content == null)
            {
                return;
            }

            var window = this.content.parent as RectTransform;
            if (window != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(window);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(this.content);
            Canvas.ForceUpdateCanvases();
        }

        private void ResetVisualState()
        {
            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = 1f;
                this.canvasGroup.interactable = false;
                this.canvasGroup.blocksRaycasts = false;
            }

            if (this.content != null)
            {
                this.content.localScale = Vector3.one;
            }
        }

        private void StopEntrance()
        {
            this.entrance.Stop();
        }
    }
}
