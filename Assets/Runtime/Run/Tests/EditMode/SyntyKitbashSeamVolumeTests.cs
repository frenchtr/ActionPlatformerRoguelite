using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Crossroads;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEditor;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.Tests.EditMode
{
    /// <summary>
    /// Locks coupler/enter wiring on Synty kitbash modules so Room.Enter and Gate throat
    /// stay aligned with Travis's intentional coupler spans (±60 Gate/Crossroads, ±110 Arena).
    /// </summary>
    public class SyntyKitbashSeamVolumeTests
    {
        private const string GatePrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestGate.prefab";

        private const string ArenaPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestOutdoorArena.prefab";

        private const string CrossroadsPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";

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
                    gates.gameObject.activeSelf,
                    Is.False,
                    "Arena edge door shells must stay off so EnchantedForestGate remains the seam.");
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
                Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-60f).Within(0.01f));
                Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(60f).Within(0.01f));

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Crossroads));
                Assert.That(room.RoomId, Is.EqualTo("Crossroads"));

                var branch = root.GetComponent<CrossroadsBranchController>();
                Assert.That(branch, Is.Not.Null);

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(120f),
                    "Enter must cover coupler-to-coupler so PlayerEntered arms Crossroads branch bootstrap.");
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

                Assert.That(root.transform.Find("DestinationA"), Is.Not.Null);
                Assert.That(root.transform.Find("DestinationB"), Is.Not.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Vector3 FindEnterSize(GameObject root)
        {
            var enter = root.transform.Find("Triggers/Enter")
                        ?? FindChildNamed(root.transform, "Enter");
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
