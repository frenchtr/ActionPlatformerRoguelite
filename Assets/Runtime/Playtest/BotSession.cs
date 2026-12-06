using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Playtest
{
    /// <summary>
    /// Watches one run: drives <see cref="BotCommandSource"/>, dismisses offerings and shops,
    /// and returns home after victory. Time scale lives on the watch panel.
    /// </summary>
    public sealed class BotSession : MonoBehaviour
    {
        private enum PlayPhase
        {
            Playing,
            WalkHome,
            Stopped,
        }

        private readonly BotSnapshotBuilder builder = new();
        private readonly BotSnapshot snapshot = new();
        private readonly List<BotShopItem> shopItems = new();

        private PlayerRoot player;
        private CharacterMovementController movement;
        private PlayerCharacterInput playerInput;
        private BotCommandSource botSource;
        private CharacterCommandSource originalSource;
        private bool capturedSource;
        private PlaytestWatchPanel panel;
        private UIRoot uiRoot;
        private OfferingScreen offering;
        private ShopScreen shop;
        private RunSummaryScreen summary;
        private PlayPhase phase = PlayPhase.Stopped;
        private bool watching;
        private bool godMode;
        private bool runAgain;
        private float requestedScale = 1f;
        private bool systemLayerClaimed;
        private float lastProgressX;
        private float lastProgressTime;
        private bool offeringHandled;
        private bool shopHandled;
        private bool shopCounterHandled;
        private bool summaryHandled;
        private bool summaryWasVisible;
        private RunOutcome summaryOutcome;

        public bool IsWatching => this.watching;

        public void Begin()
        {
            if (this.watching)
            {
                return;
            }

            this.player = this.GetComponent<PlayerRoot>() ?? this.GetComponentInParent<PlayerRoot>();
            this.movement = this.GetComponent<CharacterMovementController>()
                ?? this.GetComponentInChildren<CharacterMovementController>();
            this.playerInput = this.GetComponent<PlayerCharacterInput>()
                ?? this.GetComponentInChildren<PlayerCharacterInput>();
            this.botSource = this.GetComponent<BotCommandSource>();
            if (this.botSource == null)
            {
                this.botSource = this.gameObject.AddComponent<BotCommandSource>();
            }

            if (!this.capturedSource && this.movement != null)
            {
                this.originalSource = this.movement.CommandSource;
                if (this.originalSource == this.botSource)
                {
                    this.originalSource = this.playerInput;
                }

                this.capturedSource = true;
            }

            if (this.movement != null)
            {
                this.movement.SetCommandSource(this.botSource);
            }

            if (this.playerInput != null)
            {
                this.playerInput.enabled = false;
            }

            this.botSource.enabled = true;
            this.watching = true;
            this.phase = PlayPhase.Playing;
            this.offeringHandled = false;
            this.shopHandled = false;
            this.shopCounterHandled = false;
            this.summaryHandled = false;
            this.summaryWasVisible = false;
            this.lastProgressX = this.transform.position.x;
            this.lastProgressTime = Time.time;
            this.EnsurePanel();
            this.ApplyScale(this.requestedScale);
            Debug.Log("[Playtest] Watching. Keys: 1, 2, 4, 9 speed, 0 or P pause, G god.", this);
        }

        public void Stop()
        {
            this.watching = false;
            this.phase = PlayPhase.Stopped;
            this.SetGodMode(false);
            if (this.botSource != null)
            {
                this.botSource.SetCommand(default);
                this.botSource.enabled = false;
            }

            if (this.movement != null && this.capturedSource)
            {
                this.movement.SetCommandSource(this.originalSource);
            }

            if (this.playerInput != null)
            {
                this.playerInput.enabled = true;
            }

            this.panel?.SetStatus("Stopped");
            Debug.Log("[Playtest] Stopped.", this);
        }

        private void LateUpdate()
        {
            if (!this.watching)
            {
                return;
            }

            this.EnsurePanel();
            this.EnsureUiHooks();
            this.EnsureScreens();
            if (this.requestedScale <= 0f)
            {
                this.botSource.SetCommand(default);
                this.panel?.SetStatus("Paused");
                return;
            }

            this.ResolveModals();
            if (!this.watching)
            {
                return;
            }

            var progressedFor = Mathf.Max(0f, Time.time - this.lastProgressTime);
            this.builder.Build(this.player, this.movement, progressedFor, this.snapshot);
            this.ApplyShopVisitLatch();
            this.NoteProgress(this.snapshot.PlayerPosition.x);

            if (this.phase == PlayPhase.WalkHome
                && this.snapshot.HasRoom
                && this.snapshot.RoomType == RoomType.Home)
            {
                if (this.runAgain)
                {
                    this.phase = PlayPhase.Playing;
                    this.summaryHandled = false;
                }
                else
                {
                    this.Stop();
                    return;
                }
            }

            if (this.ModalOpen())
            {
                this.botSource.SetCommand(default);
            }
            else
            {
                this.botSource.SetCommand(RoutePolicy.Decide(this.snapshot));
            }

            this.panel?.SetStatus(this.DescribeStatus());
        }

        private void OnDestroy()
        {
            if (this.panel != null)
            {
                this.panel.StartChosen -= this.Begin;
                this.panel.ScaleChosen -= this.OnScaleChosen;
                this.panel.GodChanged -= this.SetGodMode;
                this.panel.RunAgainChanged -= this.OnRunAgainChanged;
                this.panel.StopChosen -= this.Stop;
            }
        }

        private void ResolveModals()
        {
            this.ResolveOffering();
            this.ResolveShop();
            this.ResolveSummary();
        }

        private void ResolveOffering()
        {
            if (this.offering == null || !this.offering.IsShowingChoices)
            {
                this.offeringHandled = false;
                return;
            }

            if (this.offeringHandled || this.offering.OpenChoiceCount <= 0)
            {
                return;
            }

            var index = BotModalPolicy.OfferingPick(this.offering.OpenChoiceCount);
            if (index < 0 || !this.offering.TryPickChoice(index))
            {
                return;
            }

            this.offeringHandled = true;
        }

        private void ResolveShop()
        {
            if (this.shop == null || !this.shop.IsShowingShop)
            {
                this.shopHandled = false;
                return;
            }

            if (this.shopHandled)
            {
                return;
            }

            if (this.shop.OpenStockCount == 0)
            {
                return;
            }

            this.shopItems.Clear();
            for (var i = 0; i < this.shop.OpenStockCount; i++)
            {
                if (!this.shop.TryGetOpenStock(i, out var price, out var sold))
                {
                    return;
                }

                this.shopItems.Add(new BotShopItem
                {
                    Price = price,
                    Sold = sold,
                });
            }

            var index = BotModalPolicy.FirstAffordable(this.shopItems, this.shop.OpenGold);
            if (index >= 0 && !this.shop.TryBuyItem(index))
            {
                return;
            }

            this.shop.CloseOpenShop();
            if (this.shop.IsShowingShop)
            {
                return;
            }

            this.shopHandled = true;
            this.shopCounterHandled = true;
        }

        private void ResolveSummary()
        {
            var visible = this.summary != null && this.summary.IsVisible;
            if (!visible)
            {
                if (this.summaryWasVisible)
                {
                    this.OnSummaryClosed();
                }

                this.summaryWasVisible = false;
                return;
            }

            this.summaryWasVisible = true;
            if (this.summaryHandled)
            {
                return;
            }

            this.summaryOutcome = this.summary.ShownOutcome;
            this.summary.RequestReturn();
            this.summaryHandled = true;
        }

        private void OnSummaryClosed()
        {
            if (this.summaryOutcome == RunOutcome.Death)
            {
                if (this.runAgain)
                {
                    this.summaryHandled = false;
                    this.phase = PlayPhase.Playing;
                    return;
                }

                this.Stop();
                return;
            }

            this.phase = PlayPhase.WalkHome;
            this.summaryHandled = false;
        }

        private void ApplyShopVisitLatch()
        {
            if (!this.snapshot.ShopInRange)
            {
                this.shopCounterHandled = false;
                return;
            }

            if (this.shopCounterHandled)
            {
                this.snapshot.ShopInRange = false;
            }
        }

        private bool ModalOpen()
        {
            return (this.offering != null && this.offering.IsShowingChoices)
                || (this.shop != null && this.shop.IsShowingShop)
                || (this.summary != null && this.summary.IsVisible);
        }

        private void NoteProgress(float x)
        {
            if (Mathf.Abs(x - this.lastProgressX) >= 0.35f)
            {
                this.lastProgressX = x;
                this.lastProgressTime = Time.time;
            }
        }

        private void EnsureScreens()
        {
            if (this.offering == null)
            {
                this.offering = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
            }

            if (this.shop == null)
            {
                this.shop = Object.FindFirstObjectByType<ShopScreen>(FindObjectsInactive.Include);
            }

            if (this.summary == null)
            {
                this.summary = Object.FindFirstObjectByType<RunSummaryScreen>(FindObjectsInactive.Include);
            }
        }

        private void EnsurePanel()
        {
            if (this.panel != null)
            {
                return;
            }

            this.panel = Object.FindFirstObjectByType<PlaytestWatchPanel>();
            if (this.panel == null)
            {
                var parent = this.FindSystemLayer();
                if (parent == null)
                {
                    parent = this.CreateOverlayCanvas();
                }
                else
                {
                    this.ClaimSystemLayer();
                }

                this.panel = PlaytestWatchPanel.Create(parent);
            }
            else
            {
                this.ClaimSystemLayer();
            }
            this.panel.StartChosen += this.Begin;
            this.panel.ScaleChosen += this.OnScaleChosen;
            this.panel.GodChanged += this.SetGodMode;
            this.panel.RunAgainChanged += this.OnRunAgainChanged;
            this.panel.StopChosen += this.Stop;
            this.panel.SetGodMode(this.godMode);
            this.panel.SetRunAgain(this.runAgain);
            this.panel.SetActiveScale(this.requestedScale);
        }

        private Transform FindSystemLayer()
        {
            var layers = Object.FindObjectsByType<UILayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < layers.Length; i++)
            {
                if (layers[i] != null && layers[i].LayerId == UILayerId.System)
                {
                    return layers[i].transform;
                }
            }

            return null;
        }

        private RectTransform CreateOverlayCanvas()
        {
            var canvasGo = new GameObject(
                "PlaytestWatchCanvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            return (RectTransform)canvasGo.transform;
        }

        private void ClaimSystemLayer()
        {
            this.EnsureUiHooks();
        }

        private void EnsureUiHooks()
        {
            if (this.systemLayerClaimed && this.uiRoot != null && this.uiRoot.Controller != null)
            {
                return;
            }

            if (this.uiRoot == null)
            {
                this.uiRoot = Object.FindFirstObjectByType<UIRoot>();
            }

            if (this.uiRoot == null || this.uiRoot.Controller == null)
            {
                return;
            }

            this.uiRoot.Controller.SetSystemContentActive(true);
            this.uiRoot.Controller.SetUnpausedTimeScale(this.requestedScale);
            this.systemLayerClaimed = true;
        }

        private void OnScaleChosen(float scale)
        {
            this.ApplyScale(scale);
        }

        private void ApplyScale(float scale)
        {
            if (scale < 0f)
            {
                scale = 0f;
            }

            this.requestedScale = scale;
            if (this.uiRoot == null)
            {
                this.uiRoot = Object.FindFirstObjectByType<UIRoot>();
            }

            this.uiRoot?.Controller?.SetUnpausedTimeScale(scale);
            this.panel?.SetActiveScale(scale);
        }

        private void SetGodMode(bool enabled)
        {
            this.godMode = enabled;
            if (this.player != null && this.player.Health != null)
            {
                this.player.Health.IsInvulnerable = enabled;
            }

            this.panel?.SetGodMode(enabled);
        }

        private void OnRunAgainChanged(bool enabled)
        {
            this.runAgain = enabled;
            this.panel?.SetRunAgain(enabled);
        }

        private string DescribeStatus()
        {
            var speed = this.requestedScale <= 0f ? "Paused" : $"{this.requestedScale:0}x";
            var phaseLabel = this.phase == PlayPhase.WalkHome ? "Walking home" : "Playing";
            var room = this.snapshot.HasRoom ? " " + this.snapshot.RoomType : string.Empty;
            return phaseLabel + " " + speed + room;
        }
    }
}
