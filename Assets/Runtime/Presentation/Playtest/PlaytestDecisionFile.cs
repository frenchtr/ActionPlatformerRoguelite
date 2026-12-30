using System;
using System.IO;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    /// <summary>
    /// Appends decision lines to <c>Logs/playtest-decisions.log</c> and mirrors them
    /// on the Unity console. A failed file write still leaves the console line.
    /// </summary>
    public sealed class PlaytestDecisionFile : IBotDecisionSink, IDisposable
    {
        private readonly StreamWriter writer;

        public PlaytestDecisionFile(string path)
        {
            try
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                this.writer = new StreamWriter(path, append: true)
                {
                    AutoFlush = true,
                };
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Playtest] Decision log file could not be opened: " + exception.Message);
            }
        }

        public static string ProjectLogPath()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
            return Path.Combine(projectRoot, "Logs", "playtest-decisions.log");
        }

        public void Write(string line)
        {
            Debug.Log(line);
            if (this.writer == null)
            {
                return;
            }

            try
            {
                this.writer.WriteLine(line);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Playtest] Decision log write failed: " + exception.Message);
            }
        }

        public void Dispose()
        {
            try
            {
                this.writer?.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Playtest] Decision log file could not be closed: " + exception.Message);
            }
        }
    }
}
