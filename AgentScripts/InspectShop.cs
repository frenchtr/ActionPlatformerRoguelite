using System.Text;
using UnityEngine;

public static class InspectShop
{
    public static string All()
    {
        var report = new StringBuilder();
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var transform = camera.transform;
            report.AppendLine(
                camera.name
                + " pos=" + transform.position
                + " rot=" + transform.eulerAngles
                + " ortho=" + camera.orthographic
                + " size=" + camera.orthographicSize
                + " fov=" + camera.fieldOfView
                + " near=" + camera.nearClipPlane);
        }

        return report.ToString();
    }
}
