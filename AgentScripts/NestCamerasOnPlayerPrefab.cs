using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Nests Main Camera + DefaultVirtualCamera under PlayerCharacter.prefab with UnpackTransformsOnStart.
/// unity command script run --file AgentScripts/NestCamerasOnPlayerPrefab.cs --entry NestCamerasOnPlayerPrefab.Build
/// </summary>
public static class NestCamerasOnPlayerPrefab
{
    private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    private const string MainCameraPrefabPath = "Assets/Runtime/PlayerCharacter/Main Camera.prefab";
    private const string VirtualCameraPrefabPath = "Assets/Runtime/PlayerCharacter/DefaultVirtualCamera.prefab";

    public static string Build()
    {
        var playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            // Remove previous nested cameras if re-run.
            foreach (var child in playerRoot.GetComponentsInChildren<Transform>(true))
            {
                if (child == playerRoot.transform)
                {
                    continue;
                }

                if (child.name is "Main Camera" or "DefaultVirtualCamera")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            var unpack = playerRoot.GetComponent<UnpackTransformsOnStart>();
            if (unpack == null)
            {
                unpack = playerRoot.AddComponent<UnpackTransformsOnStart>();
            }

            var list = new List<Transform>();
            var mainCamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);
            if (mainCamPrefab != null)
            {
                var mainCam = (GameObject)PrefabUtility.InstantiatePrefab(mainCamPrefab, playerRoot.transform);
                mainCam.name = "Main Camera";
                mainCam.transform.localPosition = new Vector3(0f, 4f, -14f);
                list.Add(mainCam.transform);
            }

            var vcamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VirtualCameraPrefabPath);
            if (vcamPrefab != null)
            {
                var vcam = (GameObject)PrefabUtility.InstantiatePrefab(vcamPrefab, playerRoot.transform);
                vcam.name = "DefaultVirtualCamera";
                vcam.transform.localPosition = new Vector3(0f, 4f, -14f);
                list.Add(vcam.transform);
            }

            var so = new SerializedObject(unpack);
            var prop = so.FindProperty("transformsToUnpack");
            prop.arraySize = list.Count;
            for (var i = 0; i < list.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
            return $"nested={list.Count}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }
    }
}
