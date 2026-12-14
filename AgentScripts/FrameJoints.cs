using UnityEngine;

public static class FrameJoints
{
    public static string All()
    {
        Make("WestJointCamera", new Vector3(-4.5f, 1.7f, -6.5f), new Vector3(-10f, 1.5f, -1.2f));
        Make("EastJointCamera", new Vector3(4.5f, 1.7f, -6.5f), new Vector3(10f, 1.5f, -1.2f));
        Make("BeamCamera", new Vector3(0f, 3.2f, -8f), new Vector3(0f, 5.9f, 1f));
        return "framed";
    }

    static void Make(string name, Vector3 position, Vector3 target)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        var go = new GameObject(name);
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 35f;
        camera.nearClipPlane = 0.05f;
        go.transform.position = position;
        go.transform.LookAt(target);
    }
}
