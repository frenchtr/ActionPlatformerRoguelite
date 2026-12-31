using System.Collections.Generic;
using System.Globalization;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.Players.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunSummary;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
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
        private BotDecisionLog decisionLog;
        private PlaytestDecisionFile decisionFile;
        private float sessionStartUnscaled;
        private bool pauseLogged;
        private bool modalHoldLogged;
        private string modalHoldWhy = string.Empty;

        public bool IsWatching => this.watching;

        internal UIController BoundController => this.uiRoot != null ? this.uiRoot.Controller : null;

        /// <summary>
        /// Sets the speed the watch panel shows and the unpaused gameplay speed.
        /// A pausing screen still holds the world at 0 until it closes.
        /// Returns whether a gameplay clock received the speed.
        /// </summary>
        public bool SetWatchTimeScale(float scale)
        {
            this.ApplyScale(scale);
            return this.uiRoot != null
                && this.uiRoot.Controller != null
                && this.uiRoot.Controller.HasGameplayClock;
        }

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

            // Bot-only assists stay off unless this session turns them on.
            if (this.movement != null)
            {
                this.movement.LedgeSlotAssistEnabled = false;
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
            this.sessionStartUnscaled = Time.unscaledTime;
            this.pauseLogged = false;
            this.modalHoldLogged = false;
            this.modalHoldWhy = string.Empty;
            this.OpenDecisionLog();
            this.Note(
                "Watch",
                "session started. Keys: 1, 2, 4, 9 speed, 0 or P pause, G god.",
                "scale=" + this.requestedScale.ToString("0", CultureInfo.InvariantCulture));
        }

        public void Stop()
        {
            this.Stop("watch ended");
        }

        private void Stop(string why)
        {
            var wasWatching = this.watching;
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
            if (wasWatching)
            {
                this.Note("Stop", why, BotDecisionLog.Context(this.snapshot));
                this.CloseDecisionLog();
            }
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
                if (!this.pauseLogged)
                {
                    this.pauseLogged = true;
                    this.Note("Pause", "time scale is 0", BotDecisionLog.Context(this.snapshot));
                }

                return;
            }

            if (this.pauseLogged)
            {
                this.pauseLogged = false;
                this.Note(
                    "Resume",
                    "time scale is " + this.requestedScale.ToString("0", CultureInfo.InvariantCulture),
                    BotDecisionLog.Context(this.snapshot));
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
                    this.Note("RunAgain", "reached home, start another run", BotDecisionLog.Context(this.snapshot));
                }
                else
                {
                    this.Stop("reached home");
                    return;
                }
            }

            if (this.ModalOpen())
            {
                this.botSource.SetCommand(default);
                var why = this.ModalHoldWhy();
                if (!this.modalHoldLogged || this.modalHoldWhy != why)
                {
                    this.modalHoldLogged = true;
                    this.modalHoldWhy = why;
                    this.Note("Hold", why, BotDecisionLog.Context(this.snapshot));
                }
            }
            else
            {
                this.modalHoldLogged = false;
                var decision = RoutePolicy.Decide(this.snapshot);
                this.botSource.SetCommand(decision.Command);
                this.decisionLog?.RecordRoute(Time.time, this.SessionTime(), decision, this.snapshot);
            }

            this.panel?.SetStatus(this.DescribeStatus());
        }

        private void OnDestroy()
        {
            if (this.watching)
            {
                this.Stop("session destroyed");
            }
            else
            {
                this.CloseDecisionLog();
            }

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
            this.Note(
                "Offering",
                "pick choice " + index + " of " + this.offering.OpenChoiceCount,
                BotDecisionLog.Context(this.snapshot));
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

            var gold = this.shop.OpenGold;
            var index = BotModalPolicy.FirstAffordable(this.shopItems, gold);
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
            if (index >= 0)
            {
                this.Note(
                    "Shop",
                    "buy item " + index + " for " + this.shopItems[index].Price + " with " + gold + " gold",
                    BotDecisionLog.Context(this.snapshot));
            }
            else
            {
                this.Note(
                    "Shop",
                    "close with nothing affordable, " + gold + " gold",
                    BotDecisionLog.Context(this.snapshot));
            }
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
            this.Note(
                "Summary",
                "return after " + this.summaryOutcome,
                BotDecisionLog.Context(this.snapshot));
        }

        private void OnSummaryClosed()
        {
            if (this.summaryOutcome == RunOutcome.Death)
            {
                if (this.runAgain)
                {
                    this.summaryHandled = false;
                    this.phase = PlayPhase.Playing;
                    this.Note(
                        "RunAgain",
                        "death summary closed, start another run",
                        BotDecisionLog.Context(this.snapshot));
                    return;
                }

                this.Stop("death summary closed");
                return;
            }

            this.phase = PlayPhase.WalkHome;
            this.summaryHandled = false;
            this.Note(
                "WalkHome",
                "summary closed after " + this.summaryOutcome,
                BotDecisionLog.Context(this.snapshot));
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
#if UNITY_EDITOR || DEBUG
            TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands.TimeCommands.ReleaseFallbackScope();
#endif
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

#if UNITY_EDITOR || DEBUG
            TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands.TimeCommands.ReleaseFallbackScope();
#endif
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
            var health = this.player != null
                ? this.player.GetComponent<HealthBehaviour>()
                    ?? this.player.GetComponentInChildren<HealthBehaviour>(true)
                : null;
            if (health != null)
            {
                health.IsInvulnerable = enabled;
            }

            var mana = this.player != null
                ? this.player.GetComponent<ManaBehaviour>()
                    ?? this.player.GetComponentInChildren<ManaBehaviour>(true)
                : null;
            if (mana?.Mana != null)
            {
                mana.Mana.IsFrozen = enabled;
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

        private string ModalHoldWhy()
        {
            if (this.offering != null && this.offering.IsShowingChoices)
            {
                return "offering screen is open";
            }

            if (this.shop != null && this.shop.IsShowingShop)
            {
                return "shop screen is open";
            }

            return "summary screen is open";
        }

        private void OpenDecisionLog()
        {
            this.CloseDecisionLog();
            this.decisionFile = new PlaytestDecisionFile(PlaytestDecisionFile.ProjectLogPath());
            this.decisionLog = new BotDecisionLog(this.decisionFile);
        }

        private void CloseDecisionLog()
        {
            this.decisionLog = null;
            if (this.decisionFile == null)
            {
                return;
            }

            this.decisionFile.Dispose();
            this.decisionFile = null;
        }

        private void Note(string what, string why, string context)
        {
            this.decisionLog?.Record(Time.time, this.SessionTime(), what, why, context);
        }

        private float SessionTime()
        {
            return Mathf.Max(0f, Time.unscaledTime - this.sessionStartUnscaled);
        }
    }
}
