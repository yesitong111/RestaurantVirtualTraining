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
    player.transform.position = new Vector3(0f, 0.02f, -0.95f);
    player.transform.rotation = Quaternion.Euler(0, 0, 0);
    if (cam != null) cam.transform.localRotation = Quaternion.Euler(5, 0, 0);
}
Physics.SyncTransforms();
return "POSE_SPAWN_NOMENU";
