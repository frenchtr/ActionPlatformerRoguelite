using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes
{
    public class HubPlayerPlacementTests
    {
        [Test]
        public void TryPlacePlayerAtHub_MovesPlayerToPlayerSpawn()
        {
            var hubGo = new GameObject("Hub");
            var module = hubGo.AddComponent<LevelModule>();
            hubGo.transform.position = new Vector3(50f, 0f, 0f);

            var spawnGo = new GameObject(HubPlayerPlacement.SpawnTransformName);
            spawnGo.transform.SetParent(hubGo.transform, false);
            spawnGo.transform.localPosition = new Vector3(-4f, 0.05f, 0f);

            var player = new GameObject("Player");
            player.transform.position = new Vector3(200f, -80f, 0f);

            Assert.That(HubPlayerPlacement.TryPlacePlayerAtHub(module, player.transform), Is.True);
            Assert.That(player.transform.position, Is.EqualTo(spawnGo.transform.position).Within(0.001f));
            // CinemachineCore.ResetCameraState is safe with no brains / vcams registered.

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(hubGo);
        }

        [Test]
        public void TryFindSpawn_ReturnsFalseWhenMissing()
        {
            var hubGo = new GameObject("Hub");
            var module = hubGo.AddComponent<LevelModule>();

            Assert.That(HubPlayerPlacement.TryFindSpawn(module, out var spawn), Is.False);
            Assert.That(spawn, Is.Null);

            Object.DestroyImmediate(hubGo);
        }
    }
}
