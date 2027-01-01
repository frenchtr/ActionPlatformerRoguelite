using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    /// <summary>
    /// Pipeline commands for the Play Mode iteration loop: read state, wait until
    /// Hub and the player exist, frame Scene View, capture, step, and teleport.
    /// Play, pause, and stop stay on the built-in editor.playmode commands.
    /// </summary>
    internal static class PlaytestCliCommands
    {
        private const string Group = "playtest";

        [CliGroupCommand(Group, "Read Play Mode, loaded scenes, and live player state.", Effect = CommandEffect.ReadOnly, Tags = new[] { "observability" })]
        internal static ExitCode Status(CommandContext cmd)
        {
            cmd.Result.Write(PlaytestSession.ReadStatus());
            return ExitCode.Success;
        }

        [CliGroupCommand(
            Group,
            "Wait until Play Mode is running, Gameplay and Hub are loaded, and the player exists.",
            Effect = CommandEffect.ReadOnly,
            Tags = new[] { "wait" })]
        internal static async Task<ExitCode> WaitReady(
            CommandContext cmd,
            [CliArg("timeout", "Seconds to wait before giving up.")] float timeout = 60f)
        {
            if (timeout <= 0f)
            {
                cmd.Log.Error("timeout must be greater than 0.");
                return ExitCode.InvalidUsage;
            }

            var deadline = EditorApplication.timeSinceStartup + timeout;
            PlaytestStatus status;
            while (true)
            {
                cmd.CancellationToken.ThrowIfCancellationRequested();
                status = PlaytestSession.ReadStatus();
                if (PlaytestSession.IsReady(status))
                {
                    cmd.Result.Write(status);
                    return ExitCode.Success;
                }

                if (EditorApplication.timeSinceStartup >= deadline)
                {
                    cmd.Log.Error("Play Mode did not become ready before the timeout.");
                    cmd.Result.Write(status);
                    return ExitCode.TimedOut;
                }

                await Task.Yield();
            }
        }

        [CliGroupCommand(
            Group,
            "Frame the Scene View on the player from the Game camera pose.",
            Effect = CommandEffect.Idempotent,
            Tags = new[] { "editor" })]
        internal static ExitCode FrameScene(CommandContext cmd)
        {
            if (!PlaytestSession.TryFrameScene(out var error))
            {
                cmd.Log.Error(error);
                return ExitCode.Failed;
            }

            cmd.Result.Write(PlaytestSession.ReadStatus());
            return ExitCode.Success;
        }

        [CliGroupCommand(
            Group,
            "Pause if asked, frame Scene View, capture Game View and Scene View, and return live state.",
            Effect = CommandEffect.Destructive,
            Tags = new[] { "capture", "observability" })]
        internal static async Task<ExitCode> Observe(
            CommandContext cmd,
            [CliArg("output-dir", "Directory for game.png and scene.png. Relative paths resolve from the project root.")] string outputDir = null,
            [CliArg("pause", "Pause Play Mode before capturing.")] bool pause = true,
            [CliArg("capture", "Write Game View and Scene View PNGs.")] bool capture = true)
        {
            if (pause && EditorApplication.isPlaying && !EditorApplication.isPaused)
            {
                EditorApplication.isPaused = true;
                await Task.Yield();
            }

            var warnings = new List<string>();
            var framed = PlaytestSession.TryFrameScene(out var frameError);
            if (!framed)
            {
                warnings.Add(frameError);
            }

            var result = new PlaytestObserveResult
            {
                Status = PlaytestSession.ReadStatus(),
                SceneFramed = framed,
            };

            if (capture)
            {
                var directory = PlaytestSession.ResolveCaptureDirectory(outputDir);
                Directory.CreateDirectory(directory);
                var gamePath = Path.Combine(directory, "game.png");
                var scenePath = Path.Combine(directory, "scene.png");
                if (PlaytestViewCapture.TryCaptureGameView(gamePath, warnings))
                {
                    result.GameViewPath = gamePath;
                }

                if (PlaytestViewCapture.TryCaptureSceneView(scenePath, warnings))
                {
                    result.SceneViewPath = scenePath;
                }
            }

            result.Warnings = warnings.ToArray();
            cmd.Result.Write(result);
            if (capture && (string.IsNullOrEmpty(result.GameViewPath) || string.IsNullOrEmpty(result.SceneViewPath)))
            {
                cmd.Log.Error("Observe wrote status, but one or both captures failed.");
                return ExitCode.Failed;
            }

            return ExitCode.Success;
        }

        [CliGroupCommand(
            Group,
            "Advance a paused Play Mode session by whole frames. Pauses first when the game is running.",
            Effect = CommandEffect.Additive,
            Tags = new[] { "editor/playmode" })]
        internal static async Task<ExitCode> Step(
            CommandContext cmd,
            [CliArg("frames", "How many frames to advance.")] int frames = 1,
            [CliArg("output-dir", "When set, observe after the last stepped frame.")] string outputDir = null)
        {
            if (!EditorApplication.isPlaying)
            {
                cmd.Log.Error("Step needs Play Mode.");
                return ExitCode.Failed;
            }

            if (frames < 1)
            {
                cmd.Log.Error("frames must be at least 1.");
                return ExitCode.InvalidUsage;
            }

            if (!EditorApplication.isPaused)
            {
                EditorApplication.isPaused = true;
                await Task.Yield();
            }

            for (var i = 0; i < frames; i++)
            {
                cmd.CancellationToken.ThrowIfCancellationRequested();
                var before = Time.frameCount;
                EditorApplication.Step();
                var stepDeadline = EditorApplication.timeSinceStartup + 2.0;
                while (Time.frameCount == before && EditorApplication.timeSinceStartup < stepDeadline)
                {
                    await Task.Yield();
                }

                if (Time.frameCount == before)
                {
                    cmd.Log.Error($"Frame count did not advance after step {i + 1}.");
                    cmd.Result.Write(PlaytestSession.ReadStatus());
                    return ExitCode.Failed;
                }
            }

            if (!string.IsNullOrWhiteSpace(outputDir))
            {
                return await Observe(cmd, outputDir, pause: true, capture: true);
            }

            cmd.Result.Write(PlaytestSession.ReadStatus());
            return ExitCode.Success;
        }

        [CliGroupCommand(
            Group,
            "Teleport the player through CharacterMovementController.TeleportTo so the motor keeps the new pose.",
            Effect = CommandEffect.Idempotent,
            Tags = new[] { "runtime" })]
        internal static ExitCode Teleport(
            CommandContext cmd,
            [CliArg("x", "World X.")] float x,
            [CliArg("y", "World Y.")] float y,
            [CliArg("z", "World Z.")] float z)
        {
            if (!PlaytestSession.TryTeleport(new Vector3(x, y, z), out var error))
            {
                cmd.Log.Error(error);
                return ExitCode.Failed;
            }

            cmd.Result.Write(PlaytestSession.ReadStatus());
            return ExitCode.Success;
        }
    }
}
