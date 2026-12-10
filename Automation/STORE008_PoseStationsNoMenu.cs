using UnityEngine;

foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
{
    if (canvas.name.Contains("TrainingUI") || canvas.name.Contains("HUD"))
        canvas.enabled = false;
}
var player = GameObject.Find("Player");
var cam = player != null ? player.GetComponentInChildren<Camera>() : null;
if (player != null)
{
    player.transform.position = new Vector3(0.2f, 0.02f, -1.05f);
    player.transform.rotation = Quaternion.Euler(0, 25, 0);
    if (cam != null) cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
}
Physics.SyncTransforms();
return "POSE_STATIONS_NOMENU";
