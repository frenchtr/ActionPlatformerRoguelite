using System.IO;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class PlaytestSessionTests
    {
        [Test]
        public void IsReady_RequiresPlayModeHubAndPlayer()
        {
            var status = ReadyStatus();
            Assert.That(PlaytestSession.IsReady(status), Is.True);

            status.IsPlaying = false;
            Assert.That(PlaytestSession.IsReady(status), Is.False);

            status = ReadyStatus();
            status.HubLoaded = false;
            Assert.That(PlaytestSession.IsReady(status), Is.False);

            status = ReadyStatus();
            status.HasPlayer = false;
            Assert.That(PlaytestSession.IsReady(status), Is.False);

            status = ReadyStatus();
            status.FrameCount = 0;
            Assert.That(PlaytestSession.IsReady(status), Is.False);
        }

        [Test]
        public void ReadStatus_WhenNotPlaying_IsNotReady()
        {
            Assume.That(EditorApplication.isPlaying, Is.False);

            var status = PlaytestSession.ReadStatus();

            Assert.That(status.IsPlaying, Is.False);
            Assert.That(status.IsReady, Is.False);
        }

        [Test]
        public void TryTeleport_WhenNotPlaying_Fails()
        {
            Assume.That(EditorApplication.isPlaying, Is.False);

            var moved = PlaytestSession.TryTeleport(new Vector3(1f, 2f, 3f), out var error);

            Assert.That(moved, Is.False);
            Assert.That(error, Does.Contain("Play Mode"));
        }

        [Test]
        public void ResolveCapturePath_RelativePath_ResolvesFromProjectRoot()
        {
            var resolved = PlaytestSession.ResolveCapturePath("Screenshots/playtest/game.png", "fallback.png");
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName;

            Assert.That(resolved, Is.EqualTo(Path.GetFullPath(Path.Combine(projectRoot, "Screenshots/playtest/game.png"))));
        }

        [Test]
        public void ResolveCaptureDirectory_WhenEmpty_UsesDefaultPlaytestFolder()
        {
            var resolved = PlaytestSession.ResolveCaptureDirectory(null);
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName;

            Assert.That(
                resolved,
                Is.EqualTo(Path.GetFullPath(Path.Combine(projectRoot, PlaytestSession.DefaultCaptureDirectory))));
        }

        private static PlaytestStatus ReadyStatus()
        {
            return new PlaytestStatus
            {
                IsPlaying = true,
                FrameCount = 4,
                GameplayLoaded = true,
                HubLoaded = true,
                HasPlayer = true,
            };
        }
    }
}
