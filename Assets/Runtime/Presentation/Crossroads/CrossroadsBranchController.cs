using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using UnityEngine.InputSystem;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Crossroads;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Crossroads
{
    /// <summary>
    /// Owns Crossroads path pick: preload two room-type candidates, snap/swap onto the passage to the east,
    /// commit when that passage's west airlock seals.
    /// </summary>
    public sealed class CrossroadsBranchController : MonoBehaviour
    {
        public const string CandidateIdA = "A";
        public const string CandidateIdB = "B";

        [SerializeField]
        private RoomModule room;

        [SerializeField]
        private CrossroadsDestinationInteractable destinationA;

        [SerializeField]
        private CrossroadsDestinationInteractable destinationB;

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        private ModuleStreamer streamer;
        private EncounterChainNavigator navigator;
        private EncounterChainDefinition definition;
        private RunRoomSequenceRecipe recipe;

        private Gate portalGate;
        private LevelModule crossroadsModule;
        private int portalGateIndex = -1;
        private int nextCombatIndex = -1;
        private string selectedCandidateId;
        private RoomType selectedType;
        private string selectedScene;
        private string sceneA;
        private string sceneB;
        private bool committed;
        private bool commitInFlight;
        private bool bootstrapped;
        private bool bootstrapInFlight;
        private bool bootstrapRequested;
        private bool loggedMissingRun;

        private void Awake()
        {
            if (this.room == null)
            {
                this.room = this.GetComponent<RoomModule>()
                    ?? this.GetComponentInParent<RoomModule>()
                    ?? this.GetComponentInChildren<RoomModule>(true);
            }

            this.crossroadsModule = this.GetComponent<LevelModule>()
                ?? this.GetComponentInParent<LevelModule>()
                ?? this.GetComponentInChildren<LevelModule>(true);

            this.EnsureDestinationInteractables();
        }

        private void Update()
        {
            // PlayerEntered can race ahead of streamer registration / navigator commit.
            if (!this.bootstrapped
                && this.bootstrapRequested
                && !this.bootstrapInFlight
                && this.room != null
                && this.room.IsPlayerInside())
            {
                _ = this.BootstrapAsync();
            }
        }

        private void EnsureDestinationInteractables()
        {
            if (this.destinationA == null)
            {
                this.destinationA = this.CreateDestination("DestinationA", new Vector3(-3f, 1f, 0f));
            }

            if (this.destinationB == null)
            {
                this.destinationB = this.CreateDestination("DestinationB", new Vector3(3f, 1f, 0f));
            }
        }

        private CrossroadsDestinationInteractable CreateDestination(string name, Vector3 localPosition)
        {
            var go = new GameObject(name);
            // Parent to the Room (not the leftover Rest cube) so scale stays 1×1×1.
            var parent = this.room != null ? this.room.transform : this.transform.root;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            // Keep inactive until Wire so OnEnable sees input actions.
            go.SetActive(false);

            // Visible pedestal so the interact pad reads in whitebox.
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(go.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            pedestal.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
            var pedestalCollider = pedestal.GetComponent<Collider>();
            if (pedestalCollider != null)
            {
                Destroy(pedestalCollider);
            }

            var pedestalRenderer = pedestal.GetComponent<MeshRenderer>();

            var lightGo = new GameObject("FeedbackLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            var feedbackLight = lightGo.AddComponent<Light>();
            feedbackLight.type = LightType.Point;
            feedbackLight.color = new Color(1f, 0.85f, 0.35f);
            // Authored peak; CrossroadsDestinationInteractable snaps/tweens to idle until selected.
            feedbackLight.intensity = 1.6f;
            feedbackLight.range = 4.5f;
            feedbackLight.shadows = LightShadows.None;
            feedbackLight.enabled = true;

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(2.5f, 2.5f, 2.5f);
            var interactable = go.AddComponent<CrossroadsDestinationInteractable>();
            interactable.Wire(this.actions, this.signalBus, this.inputGate);
            interactable.SetPedestalRenderer(pedestalRenderer);
            interactable.SetFeedbackLights(feedbackLight);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var mesh = labelGo.AddComponent<TextMesh>();
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.characterSize = 0.25f;
            mesh.fontSize = 64;
            mesh.color = Color.white;
            mesh.text = "…";
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                mesh.font = font;
                var renderer = labelGo.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = font.material;
                }
            }

            labelGo.AddComponent<CrossroadsPathLabelBillboard>();
            interactable.SetLabel(mesh);

            if (this.actions == null)
            {
                Debug.LogWarning(
                    "[CrossroadsBranchController] Path pad created without InputActionAsset — Interact will not fire.",
                    this);
            }

            go.SetActive(true);
            return interactable;
        }

        private void OnEnable()
        {
            if (this.room != null)
            {
                this.room.PlayerEntered += this.OnRoomEntered;
                if (this.room.IsPlayerInside())
                {
                    this.OnRoomEntered(this.room);
                }
            }

            if (this.destinationA != null)
            {
                this.destinationA.Selected += this.OnDestinationSelected;
            }

            if (this.destinationB != null)
            {
                this.destinationB.Selected += this.OnDestinationSelected;
            }
        }

        private void OnDisable()
        {
            if (this.room != null)
            {
                this.room.PlayerEntered -= this.OnRoomEntered;
            }

            if (this.destinationA != null)
            {
                this.destinationA.Selected -= this.OnDestinationSelected;
            }

            if (this.destinationB != null)
            {
                this.destinationB.Selected -= this.OnDestinationSelected;
            }

            this.UnwirePortalGate();
        }

        private void OnRoomEntered(RoomModule entered)
        {
            if (this.bootstrapped || entered != this.room)
            {
                return;
            }

            this.bootstrapRequested = true;
            _ = this.BootstrapAsync();
        }

        private async Task BootstrapAsync()
        {
            if (this.bootstrapped || this.bootstrapInFlight)
            {
                return;
            }

            this.bootstrapInFlight = true;
            try
            {
                await this.BootstrapBodyAsync();
            }
            finally
            {
                this.bootstrapInFlight = false;
            }
        }

        private async Task BootstrapBodyAsync()
        {
            if (this.bootstrapped)
            {
                return;
            }

            if (!this.TryResolveRunContext())
            {
                if (!this.loggedMissingRun)
                {
                    this.loggedMissingRun = true;
                    Debug.Log(
                        "[CrossroadsBranchController] No run in this scene — switch selection is visual only.");
                }

                this.bootstrapRequested = false;
                return;
            }

            // PlayerEntered can fire before the navigator advances onto Crossroads (seam still
            // on the west Gate). Resolve this module's chain index instead of CurrentChainIndex.
            if (!this.TryResolveCrossroadsChainIndex(out var crossroadsIndex))
            {
                Debug.LogWarning(
                    "[CrossroadsBranchController] Crossroads chain index not ready yet — will retry.");
                return;
            }

            this.portalGateIndex = crossroadsIndex + 1;
            this.nextCombatIndex = crossroadsIndex + 2;

            if (this.nextCombatIndex >= this.definition.Count
                || this.portalGateIndex >= this.definition.Count)
            {
                Debug.LogError(
                    "[CrossroadsBranchController] Chain indices out of range for the passage / next combat.");
                return;
            }

            var portalEntry = this.definition.GetEntry(this.portalGateIndex);
            if (portalEntry.RoomType != RoomType.Gate)
            {
                Debug.LogError(
                    "[CrossroadsBranchController] Expected the passage at index " +
                    $"{this.portalGateIndex}, found {portalEntry.RoomType} '{portalEntry.SceneName}'.");
                return;
            }

            // Only lock bootstrap once indices are validated — earlier failure must allow retry
            // after the navigator catches up.
            this.bootstrapped = true;

            this.streamer.SuspendChainIndex(this.nextCombatIndex);
            await this.streamer.UnloadChainIndexIfLoadedAsync(this.nextCombatIndex);

            if (this.crossroadsModule == null)
            {
                this.streamer.TryGet(crossroadsIndex, out this.crossroadsModule);
            }

            // A bad preload may have linked the next mid directly onto Crossroads — detach it
            // unless that neighbor is already the passage module.
            this.streamer.TryGet(this.portalGateIndex, out var existingPortalModule);
            if (this.crossroadsModule != null
                && this.crossroadsModule.LinkedNext != null
                && !ReferenceEquals(this.crossroadsModule.LinkedNext, existingPortalModule))
            {
                this.crossroadsModule.LinkedNext.ClearLinks();
            }

            await this.streamer.EnsureLoadedAsync(
                this.portalGateIndex,
                portalEntry.SceneName,
                this.crossroadsModule);

            if (!this.streamer.TryGetGate(this.portalGateIndex, out this.portalGate) || this.portalGate == null)
            {
                Debug.LogError(
                    "[CrossroadsBranchController] Passage missing at index " + this.portalGateIndex +
                    $" (scene '{portalEntry.SceneName}'). Is it in Editor Build Settings?");
                this.bootstrapped = false;
                this.streamer.ClearChainIndexSuspend(this.nextCombatIndex);
                return;
            }

            // Ensure Crossroads east is the passage even if a prior snap went elsewhere.
            if (this.crossroadsModule != null
                && this.portalGate.LevelModule != null
                && !ReferenceEquals(this.crossroadsModule.LinkedNext, this.portalGate.LevelModule))
            {
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(
                    this.portalGate.LevelModule,
                    this.crossroadsModule);
            }

            this.portalGate.SetGateKind(GateKind.Portal);
            this.portalGate.PrepareAirlock();
            this.portalGate.PlayerPassedThroat += this.OnPortalGatePassed;

            EncounterChainBuilder.PickCrossroadsDestinations(
                this.recipe,
                null,
                RunPacingDebug.Portrait,
                RunPacingDebug.Settings,
                out var typeA,
                out var typeB,
                out this.sceneA,
                out this.sceneB);

            this.destinationA?.Configure(CandidateIdA, typeA, this.sceneA);
            this.destinationB?.Configure(CandidateIdB, typeB, this.sceneB);

            var loadedA = await this.streamer.LoadBranchCandidateAsync(CandidateIdA, this.sceneA);
            var loadedB = await this.streamer.LoadBranchCandidateAsync(CandidateIdB, this.sceneB);
            if (loadedA == null)
            {
                Debug.LogError(
                    $"[CrossroadsBranchController] Failed to load candidate A '{this.sceneA}'.");
                this.destinationA?.SetLocked(true);
            }

            if (loadedB == null)
            {
                Debug.LogError(
                    $"[CrossroadsBranchController] Failed to load candidate B '{this.sceneB}'.");
                this.destinationB?.SetLocked(true);
            }

            if (loadedA != null && this.destinationA != null)
            {
                this.ApplySelection(this.destinationA, this.sceneA);
            }
            else if (loadedB != null && this.destinationB != null)
            {
                this.ApplySelection(this.destinationB, this.sceneB);
            }
            else
            {
                Debug.LogError(
                    "[CrossroadsBranchController] Both branch candidates failed to load — path is blocked.");
                this.bootstrapped = false;
                this.streamer.ClearChainIndexSuspend(this.nextCombatIndex);
                return;
            }

            Debug.Log(
                $"[CrossroadsBranchController] Bootstrapped at chain {crossroadsIndex}; " +
                $"passage={this.portalGateIndex} ('{portalEntry.SceneName}'), " +
                $"next combat suspended at {this.nextCombatIndex}.");
        }

        private bool TryResolveCrossroadsChainIndex(out int crossroadsIndex)
        {
            crossroadsIndex = -1;
            if (this.streamer == null || this.definition == null)
            {
                return false;
            }

            if (this.crossroadsModule == null && this.room != null)
            {
                this.crossroadsModule = this.room.LevelModule
                    ?? this.room.GetComponentInParent<LevelModule>()
                    ?? this.room.GetComponentInChildren<LevelModule>(true);
            }

            if (this.crossroadsModule != null
                && this.streamer.TryFindIndex(this.crossroadsModule, out var found)
                && found >= 0
                && found < this.definition.Count
                && this.definition.GetEntry(found).RoomType == RoomType.Crossroads)
            {
                crossroadsIndex = found;
                return true;
            }

            // Fallback once the navigator has committed onto this Crossroads slot.
            var current = this.navigator.CurrentChainIndex;
            if (current >= 0
                && current < this.definition.Count
                && this.definition.GetEntry(current).RoomType == RoomType.Crossroads)
            {
                crossroadsIndex = current;
                return true;
            }

            return false;
        }

        private void OnDestinationSelected(CrossroadsDestinationInteractable destination)
        {
            if (this.committed || destination == null)
            {
                return;
            }

            if (this.streamer == null
                || !this.streamer.TryGetBranchCandidate(destination.CandidateId, out _))
            {
                if (this.streamer != null)
                {
                    Debug.LogWarning(
                        $"[CrossroadsBranchController] Ignoring select for unloaded candidate '{destination.CandidateId}'.");
                    return;
                }

                this.PresentSelection(destination, playFeedback: true);
                return;
            }

            var scene = destination.CandidateId == CandidateIdA ? this.sceneA : this.sceneB;
            this.ApplySelection(destination, scene, playFeedback: true);
        }

        private void PresentSelection(CrossroadsDestinationInteractable destination, bool playFeedback)
        {
            this.destinationA?.SetHighlighted(destination == this.destinationA);
            this.destinationB?.SetHighlighted(destination == this.destinationB);
            if (playFeedback)
            {
                destination.PlaySelectedFeedback();
            }
            else
            {
                destination.SetHighlighted(true);
            }
        }

        private void ApplySelection(
            CrossroadsDestinationInteractable destination,
            string sceneName,
            bool playFeedback = false)
        {
            this.selectedCandidateId = destination.CandidateId;
            this.selectedType = destination.RoomType;
            this.selectedScene = sceneName;
            var portalModule = this.portalGate != null ? this.portalGate.LevelModule : null;
            this.streamer.SnapBranchCandidateToPortalEast(destination.CandidateId, portalModule);
            _ = this.EnsureExitGateEastOfSelectionAsync();
            this.PresentSelection(destination, playFeedback);

            Debug.Log(
                $"[CrossroadsBranchController] Selected {this.selectedType} ('{this.selectedScene}') " +
                $"candidate={this.selectedCandidateId}.");
        }

        /// <summary>
        /// Preload the normal Gate east of the chosen mid so the preview/commit strip is not an open void.
        /// Chain: Crossroads → passage → chosen → Gate → …
        /// </summary>
        private async Task EnsureExitGateEastOfSelectionAsync()
        {
            var exitGateIndex = this.nextCombatIndex + 1;
            if (this.streamer == null
                || this.definition == null
                || exitGateIndex >= this.definition.Count
                || string.IsNullOrEmpty(this.selectedCandidateId))
            {
                return;
            }

            var entry = this.definition.GetEntry(exitGateIndex);
            if (entry.RoomType != RoomType.Gate)
            {
                return;
            }

            LevelModule selectedModule = null;
            if (!this.streamer.TryGetBranchCandidate(this.selectedCandidateId, out selectedModule)
                || selectedModule == null)
            {
                this.streamer.TryGet(this.nextCombatIndex, out selectedModule);
            }

            if (selectedModule == null)
            {
                return;
            }

            if (this.streamer.TryGet(exitGateIndex, out var existingGate) && existingGate != null)
            {
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(existingGate, selectedModule);
                return;
            }

            await this.streamer.EnsureLoadedAsync(exitGateIndex, entry.SceneName, selectedModule);
        }

        private void OnPortalGatePassed(Gate gate)
        {
            if (this.committed || gate == null || !gate.IsPortal)
            {
                return;
            }

            // Commit synchronously before seam unlock/advance races unload or provisional preload.
            this.BeginCommit();
        }

        private void BeginCommit()
        {
            if (this.committed || this.commitInFlight)
            {
                return;
            }

            if (string.IsNullOrEmpty(this.selectedCandidateId))
            {
                Debug.LogError("[CrossroadsBranchController] Commit with no selection.");
                return;
            }

            this.commitInFlight = true;
            this.destinationA?.SetLocked(true);
            this.destinationB?.SetLocked(true);
            this.UnwirePortalGate();

            this.definition.TrySetEntry(
                this.nextCombatIndex,
                new EncounterChainEntry(this.selectedScene, this.selectedType));

            var portalModule = this.portalGate != null
                ? this.portalGate.LevelModule
                : (this.streamer.TryGet(this.portalGateIndex, out var m) ? m : null);

            _ = this.FinalizeCommitAsync(portalModule);
        }

        private async Task FinalizeCommitAsync(LevelModule portalModule)
        {
            try
            {
                if (!this.streamer.TryGetBranchCandidate(this.selectedCandidateId, out _))
                {
                    Debug.LogWarning(
                        $"[CrossroadsBranchController] Selected candidate '{this.selectedCandidateId}' " +
                        "missing at commit — reloading.");
                    var reloaded = await this.streamer.LoadBranchCandidateAsync(
                        this.selectedCandidateId,
                        this.selectedScene);
                    if (reloaded != null && portalModule != null)
                    {
                        this.streamer.SnapBranchCandidateToPortalEast(
                            this.selectedCandidateId,
                            portalModule);
                    }
                }

                var promoted = await this.streamer.PromoteBranchCandidateAsync(
                    this.selectedCandidateId,
                    this.nextCombatIndex,
                    portalModule);
                if (promoted == null)
                {
                    var fallbackId = this.selectedCandidateId == CandidateIdA ? CandidateIdB : CandidateIdA;
                    var fallbackScene = fallbackId == CandidateIdA ? this.sceneA : this.sceneB;
                    var fallbackType = fallbackId == CandidateIdA
                        ? (this.destinationA != null ? this.destinationA.RoomType : this.selectedType)
                        : (this.destinationB != null ? this.destinationB.RoomType : this.selectedType);

                    if (!this.streamer.TryGetBranchCandidate(fallbackId, out _))
                    {
                        await this.streamer.LoadBranchCandidateAsync(fallbackId, fallbackScene);
                    }

                    if (this.streamer.TryGetBranchCandidate(fallbackId, out _))
                    {
                        Debug.LogWarning(
                            $"[CrossroadsBranchController] Falling back to candidate '{fallbackId}' after promote failure.");
                        this.selectedCandidateId = fallbackId;
                        this.selectedScene = fallbackScene;
                        this.selectedType = fallbackType;
                        this.definition.TrySetEntry(
                            this.nextCombatIndex,
                            new EncounterChainEntry(this.selectedScene, this.selectedType));
                        if (portalModule != null)
                        {
                            this.streamer.SnapBranchCandidateToPortalEast(fallbackId, portalModule);
                        }

                        promoted = await this.streamer.PromoteBranchCandidateAsync(
                            fallbackId,
                            this.nextCombatIndex,
                            portalModule);
                    }
                }

                if (promoted == null)
                {
                    Debug.LogError(
                        "[CrossroadsBranchController] Commit failed — no branch candidate could be promoted.");
                    this.destinationA?.SetLocked(false);
                    this.destinationB?.SetLocked(false);
                    if (this.portalGate != null)
                    {
                        this.portalGate.PlayerPassedThroat += this.OnPortalGatePassed;
                    }

                    return;
                }

                this.committed = true;
                await this.EnsureExitGateEastOfSelectionAsync();

                // Passage seam advance often races promote while this slot was suspended,
                // leaving the exit Gate east of Shop/Elite/Horde disarmed and permanently locked.
                var runController = FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
                if (runController != null)
                {
                    await runController.RewireSeamAsync();
                }

                Debug.Log(
                    $"[CrossroadsBranchController] Committed {this.selectedType} at chain index {this.nextCombatIndex}.");
            }
            finally
            {
                this.commitInFlight = false;
            }
        }

        private void UnwirePortalGate()
        {
            if (this.portalGate != null)
            {
                this.portalGate.PlayerPassedThroat -= this.OnPortalGatePassed;
            }
        }

        private bool TryResolveRunContext()
        {
            var runController = FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            if (runController == null)
            {
                return false;
            }

            this.streamer = runController.Streamer;
            this.navigator = runController.Navigator;
            this.definition = runController.EncounterChainDefinition;
            this.recipe = runController.RoomSequenceRecipe;

            return this.streamer != null
                   && this.navigator != null
                   && this.definition != null
                   && this.recipe != null;
        }
    }
}
