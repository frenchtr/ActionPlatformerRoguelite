using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Crossroads;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEditor;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.Tests.EditMode
{
    /// <summary>
    /// Locks coupler/enter wiring on Synty kitbash modules so Room.Enter and Gate throat
    /// stay aligned with Travis's intentional coupler spans
    /// (±60 Gate/Shop/Rest/Event/Hub, ±110 Arena, ±65 Crossroads).
    /// </summary>
    public class SyntyKitbashSeamVolumeTests
    {
        private const string GatePrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestGate.prefab";

        private const string ArenaPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestOutdoorArena.prefab";

        private const string CrossroadsPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";

        private const string ShopPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.prefab";

        private const string RestPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestRest.prefab";

        private const string EventPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.prefab";

        private const string HubPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestHub.prefab";


        [Test]
        public void GateScenePrefab_UsesSyntyModuleWithThroatAndCouplerSpanEnter()
        {
            var root = PrefabUtility.LoadPrefabContents(GatePrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestGate"));
                Assert.That(root.GetComponent<Gate>(), Is.Not.Null);
                Assert.That(root.GetComponent<Gate>().ThroatTrigger, Is.Not.Null);

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-60f).Within(0.01f));
                Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(60f).Within(0.01f));

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Gate));

                var enter = FindEnterSize(root);
                Assert.That(enter.x, Is.GreaterThanOrEqualTo(120f));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void OutdoorArena_EnterSpansCouplers_AndHasNoActiveEdgeGateShell()
        {
            var root = PrefabUtility.LoadPrefabContents(ArenaPrefabPath);
            try
            {
                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-110f).Within(0.01f));
                Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(110f).Within(0.01f));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(220f),
                    "Enter must cover coupler-to-coupler so beginOnRoomEnter arms when the player crosses into the module.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover GroundFill (z:-2 scale 12) so presence is not missed on the play pad.");

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    root.GetComponent<Gate>(),
                    Is.Null,
                    "Outdoor arena must not own a Gate component — EnchantedForestGate remains the chain seam.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Crossroads_EnterSpansCouplers_AndKeepsSyntyGateVisuals()
        {
            var root = PrefabUtility.LoadPrefabContents(CrossroadsPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestCrossroads"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-65f).Within(0.01f),
                    "Preserve Travis Crossroads coupler span.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(65f).Within(0.01f),
                    "Preserve Travis Crossroads coupler span.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Crossroads));
                Assert.That(room.RoomId, Is.EqualTo("Crossroads"));

                var branch = root.GetComponentInChildren<CrossroadsBranchController>(true);
                Assert.That(branch, Is.Not.Null);

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(130f),
                    "Enter must cover ±65 couplers so PlayerEntered arms Crossroads branch bootstrap.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Crossroads keeps Synty west door + east tree portal visuals (not competing Gate modules).");

                var destA = FindChildNamed(root.transform, "DestinationA");
                var destB = FindChildNamed(root.transform, "DestinationB");
                Assert.That(destA, Is.Not.Null);
                Assert.That(destB, Is.Not.Null);

                var interactableA = destA.GetComponent<CrossroadsDestinationInteractable>();
                var interactableB = destB.GetComponent<CrossroadsDestinationInteractable>();
                Assert.That(interactableA, Is.Not.Null);
                Assert.That(interactableB, Is.Not.Null);
                Assert.That(destA.GetComponent<Collider>(), Is.Not.Null);
                Assert.That(destB.GetComponent<Collider>(), Is.Not.Null);

                var lightA = FindChildNamed(root.transform, "RuneA")?.GetComponent<Light>();
                var lightB = FindChildNamed(root.transform, "RuneD")?.GetComponent<Light>();
                Assert.That(lightA, Is.Not.Null, "Outer left runestone switch light (DestinationA feedback).");
                Assert.That(lightB, Is.Not.Null, "Outer right runestone switch light (DestinationB feedback).");
                Assert.That(
                    GetFeedbackLight(interactableA),
                    Is.SameAs(lightA),
                    "DestinationA must drive Lighting/RuneA intensity.");
                Assert.That(
                    GetFeedbackLight(interactableB),
                    Is.SameAs(lightB),
                    "DestinationB must drive Lighting/RuneD intensity.");
                Assert.That(lightA.enabled, Is.True, "Path-pad lights stay enabled.");
                Assert.That(lightB.enabled, Is.True, "Path-pad lights stay enabled.");

                // Prefab stores the authored selected peak; interactable snaps idle on Awake in play,
                // and SetHighlighted(false) snaps idle in EditMode.
                interactableA.SetHighlighted(false);
                interactableB.SetHighlighted(false);
                Assert.That(lightA.intensity, Is.EqualTo(0f).Within(0.001f));
                Assert.That(lightB.intensity, Is.EqualTo(0f).Within(0.001f));

                interactableA.SetHighlighted(true);
                interactableB.SetHighlighted(false);
                Assert.That(lightA.enabled, Is.True);
                Assert.That(lightB.enabled, Is.True);
                Assert.That(lightA.intensity, Is.GreaterThan(0.5f));
                Assert.That(lightB.intensity, Is.EqualTo(0f).Within(0.001f));

                interactableA.SetHighlighted(false);
                interactableB.SetHighlighted(true);
                Assert.That(lightA.intensity, Is.EqualTo(0f).Within(0.001f));
                Assert.That(lightB.intensity, Is.GreaterThan(0.5f));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Shop_EnterSpansCouplers_AndKeepsShopCounter()
        {
            var root = PrefabUtility.LoadPrefabContents(ShopPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestShop"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-60f).Within(0.01f),
                    "Preserve Travis Shop coupler span.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(60f).Within(0.01f),
                    "Preserve Travis Shop coupler span.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Shop));
                Assert.That(room.RoomId, Is.EqualTo("Shop"));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(120f),
                    "Enter must cover coupler-to-coupler so Shop RoomEntered fires at the seam.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                Assert.That(
                    root.GetComponentInChildren<ShopCounterInteractable>(true),
                    Is.Not.Null,
                    "Shop counter interactable must remain on the Synty stall.");

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Shop keeps Synty door visuals (not a competing Gate module).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Rest_EnterSpansCouplers_AndKeepsCampfireHeal()
        {
            var root = PrefabUtility.LoadPrefabContents(RestPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestRest"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-60f).Within(0.01f),
                    "Rest uses Gate/Shop coupler span (±60); art snap edges stay at HalfWidth ±11.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(60f).Within(0.01f),
                    "Rest uses Gate/Shop coupler span (±60); art snap edges stay at HalfWidth ±11.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Rest));
                Assert.That(room.RoomId, Is.EqualTo("Rest"));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(120f),
                    "Enter must cover coupler-to-coupler so Rest RoomEntered fires at the seam.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                Assert.That(
                    root.GetComponentInChildren<RestHealInteractable>(true),
                    Is.Not.Null,
                    "Campfire Rest heal interactable must remain on the Synty campsite.");

                var snapWest = FindChildNamed(root.transform, "SnapWest");
                var snapEast = FindChildNamed(root.transform, "SnapEast");
                Assert.That(snapWest, Is.Not.Null);
                Assert.That(snapEast, Is.Not.Null);
                Assert.That(snapWest.localPosition.x, Is.EqualTo(-11f).Within(0.01f));
                Assert.That(snapEast.localPosition.x, Is.EqualTo(11f).Within(0.01f));

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Rest keeps Synty door visuals (not a competing Gate module).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Event_EnterSpansCouplers_AndKeepsEventNpc()
        {
            var root = PrefabUtility.LoadPrefabContents(EventPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestEvent"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-60f).Within(0.01f),
                    "Event uses Gate/Shop coupler span (±60); art doors sit at HalfWidth ±12.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(60f).Within(0.01f),
                    "Event uses Gate/Shop coupler span (±60); art doors sit at HalfWidth ±12.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Event));
                Assert.That(room.RoomId, Is.EqualTo("Event"));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(120f),
                    "Enter must cover coupler-to-coupler so Event RoomEntered fires at the seam.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                Assert.That(
                    root.GetComponentInChildren<EventNpcInteractable>(true),
                    Is.Not.Null,
                    "Event NPC interactable must remain on the moonwell approach.");

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Event keeps Synty door visuals (not a competing Gate module).");

                Assert.That(FindChildNamed(root.transform, "Moonwell"), Is.Not.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Hub_EnterSpansCouplers_AndKeepsHomeInteractables()
        {
            var root = PrefabUtility.LoadPrefabContents(HubPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestHub"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-60f).Within(0.01f),
                    "Hub uses Gate/Shop coupler span (±60); art doors sit at HalfWidth ±12.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(60f).Within(0.01f),
                    "Hub uses Gate/Shop coupler span (±60); art doors sit at HalfWidth ±12.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Home));
                Assert.That(room.RoomId, Is.EqualTo("Hub"));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(120f),
                    "Enter must cover coupler-to-coupler so Hub RoomEntered fires at the seam.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                Assert.That(
                    root.GetComponentInChildren<HubMetaShopInteractable>(true),
                    Is.Not.Null,
                    "Meta shop counter must remain on the Hub workbench.");
                Assert.That(
                    root.GetComponentInChildren<HubSignatureAbilityInteractable>(true),
                    Is.Not.Null,
                    "Signature ability counter must remain on the Hub rest nook.");
                Assert.That(
                    root.GetComponentInChildren<HubStartingWeaponInteractable>(true),
                    Is.Not.Null,
                    "Starting weapon counter must remain on the Hub crate corner.");
                Assert.That(
                    FindChildNamed(root.transform, "PlayerSpawn"),
                    Is.Not.Null,
                    "PlayerSpawn required for HubPlayerPlacement after death recovery.");

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Hub keeps Synty door visuals (not a competing Gate module).");

                Assert.That(FindChildNamed(root.transform, "Home"), Is.Not.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Light GetFeedbackLight(CrossroadsDestinationInteractable interactable)
        {
            var serialized = new SerializedObject(interactable);
            var lights = serialized.FindProperty("feedbackLights");
            Assert.That(lights, Is.Not.Null);
            Assert.That(lights.arraySize, Is.GreaterThanOrEqualTo(1));
            return lights.GetArrayElementAtIndex(0).objectReferenceValue as Light;
        }

        private static Vector3 FindEnterSize(GameObject root)
        {
            var enter = root.transform.Find("Triggers/Enter")
                        ?? root.transform.Find("Triggers/EnterTrigger")
                        ?? FindChildNamed(root.transform, "Enter")
                        ?? FindChildNamed(root.transform, "EnterTrigger");
            Assert.That(enter, Is.Not.Null, "Missing Enter trigger");
            var box = enter.GetComponent<BoxCollider>();
            Assert.That(box, Is.Not.Null);
            return box.size;
        }

        private static Transform FindChildNamed(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (var i = 0; i < parent.childCount; i++)
            {
                var found = FindChildNamed(parent.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
