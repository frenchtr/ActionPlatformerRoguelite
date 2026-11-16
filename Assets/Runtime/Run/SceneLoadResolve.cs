using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Resolves the scene instance produced by an additive load without confusing
    /// duplicate scene names from concurrent or prior loads.
    /// </summary>
    public static class SceneLoadResolve
    {
        public static HashSet<ulong> CaptureLoadedSceneHandles()
        {
            var handles = new HashSet<ulong>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    handles.Add(scene.handle.GetRawData());
                }
            }

            return handles;
        }

        /// <summary>
        /// Finds a loaded scene with <paramref name="sceneName"/> whose handle was not
        /// in <paramref name="knownHandles"/> before the load started.
        /// Prefer the last match so the newest additive instance wins.
        /// </summary>
        public static bool TryFindExclusiveNewScene(
            string sceneName,
            HashSet<ulong> knownHandles,
            out Scene scene)
        {
            scene = default;
            if (string.IsNullOrEmpty(sceneName) || knownHandles == null)
            {
                return false;
            }

            var found = false;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidate = SceneManager.GetSceneAt(i);
                if (!candidate.isLoaded || candidate.name != sceneName)
                {
                    continue;
                }

                if (knownHandles.Contains(candidate.handle.GetRawData()))
                {
                    continue;
                }

                scene = candidate;
                found = true;
            }

            return found;
        }
    }
}
