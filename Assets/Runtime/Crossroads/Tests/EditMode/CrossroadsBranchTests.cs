using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Crossroads;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Crossroads
{
    public sealed class CrossroadsBranchTests
    {
        [Test]
        public void DestinationInteractable_Configure_SetsRoomTypeAndCandidateId()
        {
            var go = new GameObject("Destination");
            try
            {
                var interactable = go.AddComponent<CrossroadsDestinationInteractable>();
                Assert.That(interactable.IsConfigured, Is.False);

                interactable.Configure(CrossroadsBranchController.CandidateIdB, RoomType.Elite, "Elite");

                Assert.That(interactable.IsConfigured, Is.True);
                Assert.That(interactable.CandidateId, Is.EqualTo(CrossroadsBranchController.CandidateIdB));
                Assert.That(interactable.RoomType, Is.EqualTo(RoomType.Elite));

                interactable.SetHighlighted(true);
                interactable.SetHighlighted(false);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DestinationInteractable_SetHighlighted_TweensFeedbackLightIntensity()
        {
            var go = new GameObject("Destination");
            var lightGo = new GameObject("FeedbackLight");
            try
            {
                lightGo.transform.SetParent(go.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.enabled = true;
                light.intensity = 1.6f;

                var interactable = go.AddComponent<CrossroadsDestinationInteractable>();
                interactable.SetFeedbackLights(light);

                Assert.That(light.enabled, Is.True, "Path-pad lights stay enabled.");
                Assert.That(light.intensity, Is.EqualTo(0f).Within(0.001f), "Idle pads sit at idle intensity.");

                interactable.SetHighlighted(true);
                Assert.That(light.enabled, Is.True);
                Assert.That(
                    light.intensity,
                    Is.EqualTo(1.6f).Within(0.001f),
                    "Selected path tweens/snaps intensity up to the authored peak.");

                interactable.SetHighlighted(false);
                Assert.That(light.enabled, Is.True);
                Assert.That(
                    light.intensity,
                    Is.EqualTo(0f).Within(0.001f),
                    "Unselected path tweens/snaps intensity back to idle.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Gate_SetGateKind_Portal_IsPortal()
        {
            var go = new GameObject("PortalGate");
            try
            {
                var gate = go.AddComponent<Gate>();
                Assert.That(gate.IsPortal, Is.False);

                gate.SetGateKind(GateKind.Portal);

                Assert.That(gate.Kind, Is.EqualTo(GateKind.Portal));
                Assert.That(gate.IsPortal, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EncounterChainDefinition_TrySetEntry_PatchesNextCombatSlot()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                definition.SetEntries(
                    new[]
                    {
                        new EncounterChainEntry("Hub", RoomType.Home),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Crossroads", RoomType.Crossroads),
                        new EncounterChainEntry("PortalGate", RoomType.Gate),
                        new EncounterChainEntry("Combat_01", RoomType.Horde),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Boss", RoomType.Boss),
                        new EncounterChainEntry("Gate", RoomType.Gate),
                        new EncounterChainEntry("Hub", RoomType.Home),
                    });

                Assert.That(
                    definition.TrySetEntry(4, new EncounterChainEntry("Elite", RoomType.Elite)),
                    Is.True);
                Assert.That(definition.GetEntry(4).SceneName, Is.EqualTo("Elite"));
                Assert.That(definition.GetEntry(4).RoomType, Is.EqualTo(RoomType.Elite));

                var chain = new EncounterChain(definition);
                Assert.That(chain.GetSceneName(4), Is.EqualTo("Elite"));
                Assert.That(chain.GetRoomType(4), Is.EqualTo(RoomType.Elite));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void RoomExitClearPolicy_Crossroads_DoesNotRequireClear()
        {
            Assert.That(
                TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.RoomExitClearPolicy.RequiresClear(
                    RoomType.Crossroads),
                Is.False);
        }

        [Test]
        public void ModuleStreamer_TryFindIndex_ReturnsRegisteredModuleIndex()
        {
            var go = new GameObject("Module");
            try
            {
                var module = go.AddComponent<LevelModule>();
                var streamer = new ModuleStreamer();
                streamer.RegisterExisting(7, default, module);

                Assert.That(streamer.TryFindIndex(module, out var index), Is.True);
                Assert.That(index, Is.EqualTo(7));
                Assert.That(streamer.TryFindIndex(null, out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
