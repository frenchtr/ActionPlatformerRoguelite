using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var path = "Assets/Runtime/Content/Rooms/Environments/Rest.prefab";
var stage = PrefabStageUtility.GetCurrentPrefabStage();
var editingStage = stage != null && stage.assetPath == path;
var root = editingStage ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(path);
var campfire = root.transform.Find("Campfire");
if (campfire == null)
{
    if (!editingStage)
    {
        PrefabUtility.UnloadPrefabContents(root);
    }

    return "no Campfire under Rest";
}

var existing = campfire.Find("RestObject");
if (existing != null)
{
    Object.DestroyImmediate(existing.gameObject);
}

var restObject = new GameObject("RestObject");
restObject.transform.SetParent(campfire, false);
restObject.transform.localPosition = Vector3.zero;
restObject.transform.localRotation = Quaternion.identity;
var box = restObject.AddComponent<BoxCollider>();
box.isTrigger = true;
box.size = new Vector3(3f, 3f, 3f);
box.center = new Vector3(0f, 1f, 0f);
var heal = restObject.AddComponent<RestHealInteractable>();
var serialized = new SerializedObject(heal);
serialized.FindProperty("signalBus").objectReferenceValue =
    AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath("c96a6d90602823a428fda4f52769b95d"));
serialized.FindProperty("inputGate").objectReferenceValue =
    AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath("9386319385d2752998df3905ee9a7ebb"));
serialized.FindProperty("playerTag").stringValue = "Player";
serialized.FindProperty("promptLabel").stringValue = "Rest";
serialized.ApplyModifiedPropertiesWithoutUndo();

if (editingStage)
{
    EditorSceneManager.MarkSceneDirty(stage.scene);
    PrefabUtility.SaveAsPrefabAsset(root, path);
}
else
{
    PrefabUtility.SaveAsPrefabAsset(root, path);
    PrefabUtility.UnloadPrefabContents(root);
}

return "RestObject on Campfire local " + campfire.localPosition;
