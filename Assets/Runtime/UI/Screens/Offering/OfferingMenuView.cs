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

        private Sequence entrance;
        private int activeChoiceCount;
        private bool choicesInteractable;
        private bool[] rerollAvailable = Array.Empty<bool>();

        private InputActionAsset runtimeActions;
        private InputAction secondaryAction;
        private InputAction cancelAction;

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

            // Clone the asset here so the first open does not spend the entrance frame
            // instantiating it. A hitch on that frame would skip the lock (APR-48).
            this.BindMenuInput();
        }

        private void OnDestroy()
        {
            this.UnbindMenuInput();
            this.StopEntrance();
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

        private void LateUpdate()
        {
            // After PauseInput.Update, so Escape still counts as an open overlay and does not
            // also open the pause menu on the same press.
            if (!this.IsVisible
                || !this.choicesInteractable
                || this.cancelAction == null
                || !this.cancelAction.WasPressedThisFrame())
            {
                return;
            }

            this.NotifyCancelPressed();
        }

        private void NotifyCancelPressed()
        {
            if (!this.IsVisible || !this.choicesInteractable)
            {
                return;
            }

            this.BackChosen?.Invoke();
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
            this.EnableMenuInput();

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
            this.DisableMenuInput();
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

            this.WireControllerNavigation();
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
            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card?.Button == null || i >= this.activeChoiceCount)
                {
                    continue;
                }

                var left = i > 0 ? this.cards[i - 1]?.Button : null;
                var right = i < this.activeChoiceCount - 1 ? this.cards[i + 1]?.Button : null;
                var reroll = IsRerollNavigable(card) ? card.RerollButton : null;

                card.Button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = left,
                    selectOnRight = right,
                    selectOnDown = reroll,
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
                };
            }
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

        private void BindMenuInput()
        {
            this.UnbindMenuInput();

            if (this.actions == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Offering Menu)";
            var map = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.secondaryAction = map?.FindAction("Secondary", throwIfNotFound: false);
            this.cancelAction = map?.FindAction("Cancel", throwIfNotFound: false);
            if (this.secondaryAction == null)
            {
                Debug.LogWarning(
                    "[OfferingMenuView] Missing UI/Secondary action; gamepad West / R will not reroll.",
                    this);
            }

            if (this.cancelAction == null)
            {
                Debug.LogWarning(
                    "[OfferingMenuView] Missing UI/Cancel action; go back will not close a level-up.",
                    this);
            }
        }

        private void EnableMenuInput()
        {
            this.secondaryAction?.Enable();
            this.cancelAction?.Enable();
        }

        private void DisableMenuInput()
        {
            if (this.secondaryAction != null)
            {
                this.secondaryAction.Disable();
            }

            if (this.cancelAction != null)
            {
                this.cancelAction.Disable();
            }
        }

        private void UnbindMenuInput()
        {
            if (this.secondaryAction != null)
            {
                this.secondaryAction.Disable();
                this.secondaryAction = null;
            }

            if (this.cancelAction != null)
            {
                this.cancelAction.Disable();
                this.cancelAction = null;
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
