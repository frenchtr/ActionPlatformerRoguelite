using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Crossroads
{
    /// <summary>
    /// Owns Crossroads path pick: preload two room-type candidates, snap/swap onto PortalGate east,
    /// commit when the PortalGate west airlock seals.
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
        private bool bootstrapped;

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

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(2.5f, 2.5f, 2.5f);
            var interactable = go.AddComponent<CrossroadsDestinationInteractable>();
            interactable.Wire(this.actions, this.signalBus, this.inputGate);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2f, 0f);
            var mesh = labelGo.AddComponent<TextMesh>();
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.characterSize = 0.12f;
            mesh.fontSize = 64;
            mesh.color = Color.white;
            mesh.text = "…";
            interactable.SetLabel(mesh);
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

            _ = this.BootstrapAsync();
        }

        private async Task BootstrapAsync()
        {
            if (this.bootstrapped)
            {
                return;
            }

            if (!this.TryResolveRunContext())
            {
                Debug.LogError("[CrossroadsBranchController] Run context missing — cannot branch.");
                return;
            }

            this.bootstrapped = true;

            var current = this.navigator.CurrentChainIndex;
            this.portalGateIndex = current + 1;
            this.nextCombatIndex = current + 2;

            if (this.definition == null
                || this.nextCombatIndex >= this.definition.Count
                || this.portalGateIndex >= this.definition.Count)
            {
                Debug.LogError(
                    "[CrossroadsBranchController] Chain indices out of range for PortalGate / next combat.");
                return;
            }

            this.streamer.SuspendChainIndex(this.nextCombatIndex);
            await this.streamer.UnloadChainIndexIfLoadedAsync(this.nextCombatIndex);

            if (this.crossroadsModule == null && this.streamer.TryGet(current, out var module))
            {
                this.crossroadsModule = module;
            }

            await this.streamer.EnsureLoadedAsync(
                this.portalGateIndex,
                this.definition.GetEntry(this.portalGateIndex).SceneName,
                this.crossroadsModule);

            if (!this.streamer.TryGetGate(this.portalGateIndex, out this.portalGate) || this.portalGate == null)
            {
                Debug.LogError(
                    "[CrossroadsBranchController] PortalGate missing at index " + this.portalGateIndex);
                return;
            }

            this.portalGate.SetGateKind(GateKind.Portal);
            this.portalGate.PrepareAirlock();
            this.portalGate.PlayerPassedThroat += this.OnPortalGatePassed;

            EncounterChainBuilder.PickCrossroadsDestinations(
                this.recipe,
                null,
                out var typeA,
                out var typeB,
                out this.sceneA,
                out this.sceneB);

            this.destinationA?.Configure(CandidateIdA, typeA, this.sceneA);
            this.destinationB?.Configure(CandidateIdB, typeB, this.sceneB);

            await this.streamer.LoadBranchCandidateAsync(CandidateIdA, this.sceneA);
            await this.streamer.LoadBranchCandidateAsync(CandidateIdB, this.sceneB);

            if (this.destinationA != null)
            {
                this.ApplySelection(this.destinationA, this.sceneA);
            }
        }

        private void OnDestinationSelected(CrossroadsDestinationInteractable destination)
        {
            if (this.committed || destination == null)
            {
                return;
            }

            var scene = destination.CandidateId == CandidateIdA ? this.sceneA : this.sceneB;
            this.ApplySelection(destination, scene);
        }

        private void ApplySelection(CrossroadsDestinationInteractable destination, string sceneName)
        {
            this.selectedCandidateId = destination.CandidateId;
            this.selectedType = destination.RoomType;
            this.selectedScene = sceneName;
            var portalModule = this.portalGate != null ? this.portalGate.LevelModule : null;
            this.streamer.SnapBranchCandidateToPortalEast(destination.CandidateId, portalModule);
            Debug.Log(
                $"[CrossroadsBranchController] Selected {this.selectedType} ('{this.selectedScene}') " +
                $"candidate={this.selectedCandidateId}.");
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
            if (this.committed)
            {
                return;
            }

            this.committed = true;
            this.destinationA?.SetLocked(true);
            this.destinationB?.SetLocked(true);
            this.UnwirePortalGate();

            if (string.IsNullOrEmpty(this.selectedCandidateId))
            {
                Debug.LogError("[CrossroadsBranchController] Commit with no selection.");
                return;
            }

            this.definition.TrySetEntry(
                this.nextCombatIndex,
                new EncounterChainEntry(this.selectedScene, this.selectedType));

            var portalModule = this.portalGate != null
                ? this.portalGate.LevelModule
                : (this.streamer.TryGet(this.portalGateIndex, out var m) ? m : null);

            _ = this.streamer.PromoteBranchCandidateAsync(
                this.selectedCandidateId,
                this.nextCombatIndex,
                portalModule);

            Debug.Log(
                $"[CrossroadsBranchController] Committed {this.selectedType} at chain index {this.nextCombatIndex}.");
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
