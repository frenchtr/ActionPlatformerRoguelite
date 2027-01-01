using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    /// <summary>
    /// Writes Game View and Scene View PNGs after Scene View framing. Prefers the
    /// Pipeline capture helpers so overlay HUD stays in the Game View file.
    /// </summary>
    public static class PlaytestViewCapture
    {
        private const int DefaultWidth = 1280;
        private const int DefaultHeight = 720;
        private const string CaptureCommandsTypeName =
            "Unity.Pipeline.Editor.Commands.Capture.CaptureCommands, Unity.Pipeline.Editor";

        public static bool TryCaptureGameView(string outputPath, List<string> warnings)
        {
            if (TryPipelineCapture("CaptureGameView", outputPath, "screen", warnings))
            {
                return File.Exists(outputPath);
            }

            return TryCaptureCamera(Camera.main, outputPath, warnings, "Game View");
        }

        public static bool TryCaptureSceneView(string outputPath, List<string> warnings)
        {
            if (TryPipelineCapture("CaptureSceneView", outputPath, "camera", warnings))
            {
                return File.Exists(outputPath);
            }

            var sceneView = SceneView.lastActiveSceneView;
            var camera = sceneView != null ? sceneView.camera : null;
            return TryCaptureCamera(camera, outputPath, warnings, "Scene View");
        }

        private static bool TryPipelineCapture(
            string methodName,
            string outputPath,
            string source,
            List<string> warnings)
        {
            try
            {
                var type = Type.GetType(CaptureCommandsTypeName);
                if (type == null)
                {
                    warnings.Add("Pipeline capture helpers are not loaded; falling back to a camera render.");
                    return false;
                }

                EnsureDirectory(outputPath);
                MethodInfo method;
                object[] args;
                if (methodName == "CaptureGameView")
                {
                    method = type.GetMethod(
                        methodName,
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null,
                        new[]
                        {
                            typeof(int), typeof(int), typeof(string), typeof(string),
                            typeof(bool), typeof(int), typeof(string), typeof(string),
                        },
                        null);
                    args = new object[]
                    {
                        DefaultWidth, DefaultHeight, null, outputPath, false, 0, source, null,
                    };
                }
                else
                {
                    method = type.GetMethod(
                        methodName,
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null,
                        new[]
                        {
                            typeof(int), typeof(int), typeof(string),
                            typeof(bool), typeof(int), typeof(string),
                        },
                        null);
                    args = new object[]
                    {
                        DefaultWidth, DefaultHeight, outputPath, false, 0, source,
                    };
                }

                if (method == null)
                {
                    warnings.Add($"Pipeline {methodName} was not found; falling back to a camera render.");
                    return false;
                }

                method.Invoke(null, args);
                return File.Exists(outputPath);
            }
            catch (Exception exception)
            {
                var inner = exception is TargetInvocationException invocation && invocation.InnerException != null
                    ? invocation.InnerException
                    : exception;
                warnings.Add($"Pipeline {methodName} failed: {inner.Message}");
                return false;
            }
        }

        private static bool TryCaptureCamera(
            Camera camera,
            string outputPath,
            List<string> warnings,
            string label)
        {
            if (camera == null)
            {
                warnings.Add($"{label} capture failed: no camera.");
                return false;
            }

            EnsureDirectory(outputPath);
            var renderTexture = new RenderTexture(DefaultWidth, DefaultHeight, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                if (!TryRenderCamera(camera, renderTexture))
                {
                    warnings.Add($"{label} capture failed: the camera did not render.");
                    return false;
                }

                RenderTexture.active = renderTexture;
                texture = new Texture2D(DefaultWidth, DefaultHeight, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, DefaultWidth, DefaultHeight), 0, 0);
                texture.Apply();
                File.WriteAllBytes(outputPath, texture.EncodeToPNG());
                return true;
            }
            catch (Exception exception)
            {
                warnings.Add($"{label} capture failed: {exception.Message}");
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                if (texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }

                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static bool TryRenderCamera(Camera camera, RenderTexture destination)
        {
            var request = new RenderPipeline.StandardRequest
            {
                destination = destination,
            };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
                return true;
            }

            var previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = destination;
                camera.Render();
                return true;
            }
            finally
            {
                camera.targetTexture = previousTarget;
            }
        }

        private static void EnsureDirectory(string outputPath)
        {
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }
    }
}
